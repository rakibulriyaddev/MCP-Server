using Microsoft.Extensions.Options;

namespace MyMcpServer;

/// <summary>
/// When <see cref="McpHttpOptions.ApiKey"/> is set, requires <c>X-Api-Key</c> for <c>/mcp</c> and <c>/invoke</c>.
/// </summary>
public sealed class McpApiKeyMiddleware(RequestDelegate next, IOptions<McpHttpOptions> options)
{
    private readonly string? _apiKey = options.Value.ApiKey;

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path;
        var needsKey = path.StartsWithSegments("/mcp")
            || string.Equals(path.Value, "/invoke", StringComparison.OrdinalIgnoreCase);
        if (!needsKey)
        {
            await next(context);
            return;
        }

        if (string.IsNullOrEmpty(_apiKey))
        {
            await next(context);
            return;
        }

        if (!context.Request.Headers.TryGetValue("X-Api-Key", out var provided) ||
            !string.Equals(provided.ToString(), _apiKey, StringComparison.Ordinal))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.ContentType = "text/plain; charset=utf-8";
            await context.Response.WriteAsync("Invalid or missing X-Api-Key header.", context.RequestAborted);
            return;
        }

        await next(context);
    }
}
