using ChatApp.Settings;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using System.Text;
using System.Text.Json;

namespace ChatApp.Services;

/// <summary>
/// Single MCP client over stdio (one child process). Tool calls are serialized with a lock — one at a time.
/// </summary>
public sealed class McpStdioSession : IAsyncDisposable
{
    private readonly IOptions<McpServerSettings> _options;
    private readonly IHostEnvironment _environment;
    private readonly ILoggerFactory _loggerFactory;
    private readonly ILogger<McpStdioSession> _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private McpClient? _client;

    public McpStdioSession(
        IOptions<McpServerSettings> options,
        IHostEnvironment environment,
        ILoggerFactory loggerFactory,
        ILogger<McpStdioSession> logger)
    {
        _options = options;
        _environment = environment;
        _loggerFactory = loggerFactory;
        _logger = logger;
    }

    public async Task<string?> InvokeToolAsync(string toolName, string argumentsJson, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var client = await EnsureClientAsync(cancellationToken).ConfigureAwait(false);
            var args = McpArgumentBinder.ToArguments(argumentsJson);
            var result = await client.CallToolAsync(toolName, args, cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            return ExtractResultText(result);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "MCP stdio tool {Tool} failed", toolName);
            return null;
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<McpClient> EnsureClientAsync(CancellationToken cancellationToken)
    {
        if (_client is not null)
            return _client;

        var stdio = _options.Value.Stdio;
        var cwd = string.IsNullOrWhiteSpace(stdio.WorkingDirectory)
            ? _environment.ContentRootPath
            : Path.IsPathRooted(stdio.WorkingDirectory)
                ? stdio.WorkingDirectory
                : Path.GetFullPath(Path.Combine(_environment.ContentRootPath, stdio.WorkingDirectory));

        var transport = new StdioClientTransport(new StdioClientTransportOptions
        {
            Name = "MyMcpServer",
            Command = string.IsNullOrWhiteSpace(stdio.Command) ? "dotnet" : stdio.Command,
            Arguments = stdio.Arguments ?? [],
            WorkingDirectory = cwd,
            ShutdownTimeout = TimeSpan.FromSeconds(10)
        });

        _logger.LogInformation(
            "Starting MCP stdio server: {Command} {Args} (cwd={Cwd})",
            stdio.Command,
            string.Join(" ", stdio.Arguments ?? []),
            cwd);

        var client = await McpClient.CreateAsync(
                transport,
                loggerFactory: _loggerFactory,
                cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        _client = client;
        return _client;
    }

    private static string ExtractResultText(CallToolResult result)
    {
        if (result.Content is null || result.Content.Count == 0)
        {
            if (result.IsError == true)
                return "{\"error\":\"tool error (no content)\"}";
            return string.Empty;
        }

        var sb = new StringBuilder();
        foreach (var block in result.Content)
        {
            if (block is TextContentBlock txt)
            {
                var t = txt.Text;
                if (!string.IsNullOrEmpty(t))
                    sb.Append(t);
            }
        }

        var text = sb.ToString();
        if (result.IsError == true && string.IsNullOrEmpty(text))
            return "{\"error\":\"tool error\"}";
        return text;
    }

    public async ValueTask DisposeAsync()
    {
        _gate.Dispose();
        if (_client is not null)
            await _client.DisposeAsync().ConfigureAwait(false);
    }
}

internal static class McpArgumentBinder
{
    public static IReadOnlyDictionary<string, object?> ToArguments(string argumentsJson)
    {
        var root = JsonSerializer.Deserialize<JsonElement>(
            string.IsNullOrWhiteSpace(argumentsJson) ? "{}" : argumentsJson);

        var dict = new Dictionary<string, object?>();
        foreach (var prop in root.EnumerateObject())
            dict[prop.Name] = JsonElementToObject(prop.Value);

        return dict;
    }

    private static object? JsonElementToObject(JsonElement e) => e.ValueKind switch
    {
        JsonValueKind.String => e.GetString(),
        JsonValueKind.Number => e.TryGetInt32(out var i) ? i : e.TryGetInt64(out var l) ? l : e.GetDouble(),
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        JsonValueKind.Null => null,
        JsonValueKind.Array => e.EnumerateArray().Select(JsonElementToObject).ToList(),
        JsonValueKind.Object => e.EnumerateObject().ToDictionary(p => p.Name, p => JsonElementToObject(p.Value)),
        _ => e.GetRawText()
    };
}
