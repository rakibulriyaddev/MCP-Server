using System.Text.Json;

namespace MyMcpServer;

/// <summary>Dispatches <c>list_directory</c> / <c>read_file</c> for HTTP <c>/invoke</c> bridge.</summary>
public class McpFilesystemToolDispatcher(FilesystemToolService fs)
{
    public async Task<McpToolDispatchResult> DispatchAsync(string toolName, JsonElement arguments, CancellationToken cancellationToken)
    {
        try
        {
            var result = toolName switch
            {
                "list_directory" => fs.ListDirectory(arguments),
                "read_file" => await fs.ReadFileAsync(arguments, cancellationToken),
                _ => throw new InvalidOperationException($"Unknown tool: {toolName}")
            };
            return McpToolDispatchResult.Ok(result);
        }
        catch (InvalidOperationException ex) when (ex.Message.StartsWith("Unknown tool:", StringComparison.Ordinal))
        {
            return McpToolDispatchResult.ClientError(ex.Message);
        }
        catch (Exception ex)
        {
            return McpToolDispatchResult.ServerError(ex.Message);
        }
    }
}

public readonly record struct McpToolDispatchResult(bool Succeeded, string? Text, string? ErrorMessage, bool IsClientError)
{
    public static McpToolDispatchResult Ok(string text) => new(true, text, null, false);

    public static McpToolDispatchResult ClientError(string message) => new(false, null, message, true);

    public static McpToolDispatchResult ServerError(string message) => new(false, null, message, false);
}
