using Anthropic.SDK;
using Anthropic.SDK.Common;
using Anthropic.SDK.Messaging;
using CommonTool = Anthropic.SDK.Common.Tool;
using ChatApp.Settings;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace ChatApp.Services;

public class AiService
{
    private readonly AnthropicClient _client;
    private readonly McpService _mcpService;
    private readonly AiSettings _settings;
    private readonly ILogger<AiService> _logger;

    public AiService(IOptions<AiSettings> settings, McpService mcpService, ILogger<AiService> logger)
    {
        _settings = settings.Value;
        _mcpService = mcpService;
        _logger = logger;
        _client = new AnthropicClient(_settings.ApiKey);
    }

    public async IAsyncEnumerable<string> StreamResponseAsync(
        string userMessage,
        List<(string Role, string Content)> history,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var messages = history
            .Select(h => new Message(
                h.Role == "user" ? RoleType.User : RoleType.Assistant,
                h.Content))
            .ToList();

        messages.Add(new Message(RoleType.User, userMessage));

        var tools = BuildFilesystemTools();

        const int maxToolRounds = 16;
        MessageResponse? lastResponse = null;

        for (var round = 0; round < maxToolRounds; round++)
        {
            var toolParams = new MessageParameters
            {
                Messages = messages,
                MaxTokens = 3000,
                Model = _settings.Model,
                Stream = false,
                Temperature = 0,
                Tools = tools
            };

            lastResponse = await _client.Messages.GetClaudeMessageAsync(toolParams, cancellationToken);

            if (!string.Equals(lastResponse.StopReason, "tool_use", StringComparison.OrdinalIgnoreCase))
                break;

            messages.Add(new Message
            {
                Role = RoleType.Assistant,
                Content = lastResponse.Content
            });

            var toolResults = new List<ContentBase>();
            foreach (var block in lastResponse.Content ?? [])
            {
                if (block is ToolUseContent tu)
                {
                    var result = await ExecuteToolViaMcpAsync(tu, cancellationToken);
                    toolResults.Add(new ToolResultContent
                    {
                        ToolUseId = tu.Id,
                        Content = new List<ContentBase> { new TextContent { Text = result } }
                    });
                }
            }

            if (toolResults.Count == 0)
                break;

            messages.Add(new Message
            {
                Role = RoleType.User,
                Content = toolResults
            });
        }

        // Final assistant text (after any tool rounds): stream to UI in small chunks
        if (lastResponse != null &&
            string.Equals(lastResponse.StopReason, "tool_use", StringComparison.OrdinalIgnoreCase))
        {
            yield return "Stopped: tool round limit reached or no tool results. Try a narrower path or smaller folder.";
            yield break;
        }

        var finalText = ExtractAssistantText(lastResponse);
        if (string.IsNullOrEmpty(finalText))
        {
            yield return "(No response text.)";
            yield break;
        }

        const int chunkSize = 32;
        for (var i = 0; i < finalText.Length; i += chunkSize)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var len = Math.Min(chunkSize, finalText.Length - i);
            yield return finalText.Substring(i, len);
            await Task.Yield();
        }
    }

    private static string ExtractAssistantText(MessageResponse? response)
    {
        if (response?.Content == null)
            return string.Empty;

        var parts = new List<string>();
        foreach (var block in response.Content)
        {
            if (block is TextContent tc && !string.IsNullOrEmpty(tc.Text))
                parts.Add(tc.Text);
        }

        return string.Join("", parts);
    }

    private static IList<CommonTool> BuildFilesystemTools()
    {
        var listDir = new Function(
            "list_directory",
            "List files and subdirectories at a path. Paths must stay under the MCP server's configured root.",
            """{"type":"object","properties":{"path":{"type":"string","description":"Directory path relative to allowed root (e.g. \".\" or \"Documents\")"}},"required":["path"]}""");

        var readFile = new Function(
            "read_file",
            "Read a text file under the allowed root. Large files may be truncated.",
            """{"type":"object","properties":{"path":{"type":"string","description":"File path relative to allowed root"},"max_bytes":{"type":"integer","description":"Max bytes to read (default 65536)"}},"required":["path"]}""");

        return new List<CommonTool> { new(listDir), new(readFile) };
    }

    private async Task<string> ExecuteToolViaMcpAsync(ToolUseContent tu, CancellationToken cancellationToken)
    {
        try
        {
            var argsJson = tu.Input?.ToJsonString() ?? "{}";

            return await _mcpService.InvokeToolAsync(tu.Name, argsJson, cancellationToken)
                   ?? "{\"error\":\"tool returned empty\"}";
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Tool {Name} failed", tu.Name);
            return JsonSerializer.Serialize(new { error = ex.Message });
        }
    }
}
