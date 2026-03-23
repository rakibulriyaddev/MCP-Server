using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;
using MyMcpServer;
using MyMcpServer.Tools;

// Stdio (default): Cursor / local MCP. HTTP (--http): /mcp (MCP) + POST /invoke (ChatApp bridge, local only).
if (ShouldUseHttp(args))
    await RunHttpAsync(args);
else
    await RunStdioAsync(args);

static bool ShouldUseHttp(string[] args) =>
    args.Any(static a => string.Equals(a, "--http", StringComparison.OrdinalIgnoreCase))
    || string.Equals(Environment.GetEnvironmentVariable("MCP_TRANSPORT"), "http", StringComparison.OrdinalIgnoreCase);

static void AddFilesystemServices(IServiceCollection services, IConfiguration configuration)
{
    services.Configure<FilesystemSettings>(
        configuration.GetSection(FilesystemSettings.SectionName));
    services.AddSingleton<FilesystemToolService>();
    services.AddSingleton<McpFilesystemToolDispatcher>();
}

static IMcpServerBuilder ConfigureMcpTools(IMcpServerBuilder mcp) =>
    mcp
        .WithToolsFromAssembly(typeof(SampleTools).Assembly)
        .WithTools<FilesystemTools>();

static async Task RunStdioAsync(string[] args)
{
    var builder = Host.CreateApplicationBuilder(args);
    builder.Logging.AddConsole(consoleLogOptions =>
    {
        consoleLogOptions.LogToStandardErrorThreshold = LogLevel.Trace;
    });

    AddFilesystemServices(builder.Services, builder.Configuration);

    ConfigureMcpTools(builder.Services.AddMcpServer().WithStdioServerTransport());

    await builder.Build().RunAsync();
}

static async Task RunHttpAsync(string[] args)
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Services.Configure<McpHttpOptions>(
        builder.Configuration.GetSection(McpHttpOptions.SectionName));

    AddFilesystemServices(builder.Services, builder.Configuration);

    ConfigureMcpTools(builder.Services.AddMcpServer().WithHttpTransport());

    var app = builder.Build();

    if (!app.Environment.IsDevelopment())
        app.UseHttpsRedirection();

    app.UseMiddleware<McpApiKeyMiddleware>();

    app.MapGet("/health", (FilesystemToolService fs) => Results.Json(new
    {
        ok = true,
        service = "MyMcpServer",
        transport = "http",
        root = fs.AllowedRoot,
        mcpStreamableHttp = "/mcp",
        mcpSseLegacy = "/mcp/sse",
        chatBridgeInvoke = "/invoke"
    }));

    app.MapPost("/invoke", InvokeFilesystemToolAsync);

    app.MapMcp("/mcp");

    await app.RunAsync();
}

static async Task<IResult> InvokeFilesystemToolAsync(
    HttpRequest request,
    McpFilesystemToolDispatcher dispatcher,
    CancellationToken cancellationToken)
{
    using var doc = await JsonDocument.ParseAsync(request.Body, cancellationToken: cancellationToken);
    var root = doc.RootElement;

    if (!root.TryGetProperty("tool", out var toolEl))
        return TypedResults.BadRequest(new { error = "Missing tool name" });

    var toolName = toolEl.GetString();
    if (string.IsNullOrEmpty(toolName))
        return TypedResults.BadRequest(new { error = "Missing tool name" });

    var args = root.TryGetProperty("arguments", out var ap) && ap.ValueKind == JsonValueKind.Object
        ? ap
        : JsonSerializer.Deserialize<JsonElement>("{}")!;

    var outcome = await dispatcher.DispatchAsync(toolName, args, cancellationToken);
    if (outcome.Succeeded)
        return TypedResults.Text(outcome.Text!, "text/plain; charset=utf-8");

    var payload = new { error = outcome.ErrorMessage };
    return outcome.IsClientError
        ? TypedResults.BadRequest(payload)
        : TypedResults.Json(payload, statusCode: StatusCodes.Status500InternalServerError);
}
