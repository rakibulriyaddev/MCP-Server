using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol.Server;

namespace MyMcpServer.Tools;

/// <summary>
/// Filesystem MCP tools (Cursor / HTTP). Instance is created per invocation with DI.
/// </summary>
public sealed class FilesystemTools(FilesystemToolService filesystem)
{
    [McpServerTool]
    [Description("List files and subdirectories at a path under the configured allowed root.")]
    public string List_directory(
        [Description("Directory path relative to allowed root (e.g. \".\" or \"src\")")] string path)
    {
        var rel = string.IsNullOrEmpty(path) ? "." : path;
        var args = JsonSerializer.SerializeToElement(new { path = rel });
        return filesystem.ListDirectory(args);
    }

    [McpServerTool]
    [Description("Read a UTF-8 text file under the allowed root. Large files may be truncated.")]
    public Task<string> Read_file(
        [Description("File path relative to allowed root")] string path,
        [Description("Max bytes to read (default 65536, max 2000000)")] int? max_bytes,
        CancellationToken cancellationToken)
    {
        JsonElement args = max_bytes is { } m
            ? JsonSerializer.SerializeToElement(new { path, max_bytes = m })
            : JsonSerializer.SerializeToElement(new { path });
        return filesystem.ReadFileAsync(args, cancellationToken);
    }
}
