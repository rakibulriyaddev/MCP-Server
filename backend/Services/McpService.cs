using ChatApp.Settings;
using Microsoft.Extensions.Options;
using System.Text;
using System.Text.Json;

namespace ChatApp.Services;

/// <summary>
/// Invokes filesystem tools on <strong>MyMcpServer</strong> using either <see cref="McpServerSettings.Transport"/> <c>Http</c>
/// (<c>POST /invoke</c>) or <c>Stdio</c> (MCP client subprocess).
/// </summary>
public class McpService
{
    private readonly IOptions<McpServerSettings> _options;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly McpStdioSession _stdioSession;
    private readonly ILogger<McpService> _logger;

    public McpService(
        IOptions<McpServerSettings> options,
        IHttpClientFactory httpClientFactory,
        McpStdioSession stdioSession,
        ILogger<McpService> logger)
    {
        _options = options;
        _httpClientFactory = httpClientFactory;
        _stdioSession = stdioSession;
        _logger = logger;
    }

    public Task<string?> InvokeToolAsync(string toolName, string argumentsJson, CancellationToken cancellationToken = default)
    {
        var mode = _options.Value.Transport?.Trim() ?? "Http";
        if (string.Equals(mode, "Stdio", StringComparison.OrdinalIgnoreCase))
            return _stdioSession.InvokeToolAsync(toolName, argumentsJson, cancellationToken);

        if (!string.Equals(mode, "Http", StringComparison.OrdinalIgnoreCase))
            _logger.LogWarning("Unknown McpServer:Transport '{Mode}'; using Http", mode);

        return InvokeHttpAsync(toolName, argumentsJson, cancellationToken);
    }

    private async Task<string?> InvokeHttpAsync(string toolName, string argumentsJson, CancellationToken cancellationToken)
    {
        try
        {
            var args = JsonSerializer.Deserialize<JsonElement>(
                string.IsNullOrWhiteSpace(argumentsJson) ? "{}" : argumentsJson);
            var json = JsonSerializer.Serialize(new { tool = toolName, arguments = args });
            using var content = new StringContent(json, Encoding.UTF8, "application/json");

            var client = _httpClientFactory.CreateClient("Mcp");
            using var request = new HttpRequestMessage(HttpMethod.Post, "invoke") { Content = content };
            if (!string.IsNullOrEmpty(_options.Value.ApiKey))
                request.Headers.TryAddWithoutValidation("X-Api-Key", _options.Value.ApiKey);

            var response = await client.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("MCP invoke returned {Status} for tool {Tool}", response.StatusCode, toolName);
                return null;
            }

            return await response.Content.ReadAsStringAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "MCP HTTP tool {Tool} failed (is MyMcpServer running with --http?)", toolName);
            return null;
        }
    }
}
