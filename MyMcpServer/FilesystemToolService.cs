using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace MyMcpServer;

public class FilesystemToolService
{
    private readonly string _allowedRootFull;

    public FilesystemToolService(IOptions<FilesystemSettings> options)
    {
        var configured = options.Value.AllowedRoot?.Trim();
        _allowedRootFull = string.IsNullOrEmpty(configured)
            ? Path.GetFullPath(Directory.GetCurrentDirectory())
            : Path.GetFullPath(configured);
    }

    public string AllowedRoot => _allowedRootFull;

    public string ListDirectory(JsonElement arguments)
    {
        var rel = arguments.TryGetProperty("path", out var p) ? p.GetString() ?? "." : ".";
        var dir = SafeResolve(rel);
        if (!Directory.Exists(dir))
            throw new InvalidOperationException($"Not found: {rel}");

        var entries = new List<object>();
        foreach (var fullPath in Directory.EnumerateFileSystemEntries(dir))
        {
            entries.Add(new
            {
                name = Path.GetFileName(fullPath),
                type = Directory.Exists(fullPath) ? "directory" : File.Exists(fullPath) ? "file" : "other"
            });
        }

        return JsonSerializer.Serialize(entries, new JsonSerializerOptions { WriteIndented = true });
    }

    public async Task<string> ReadFileAsync(JsonElement arguments, CancellationToken cancellationToken = default)
    {
        if (!arguments.TryGetProperty("path", out var pathEl))
            throw new InvalidOperationException("read_file requires path");
        var rel = pathEl.GetString() ?? throw new InvalidOperationException("path must be a string");
        var filePath = SafeResolve(rel);
        if (!File.Exists(filePath))
            throw new InvalidOperationException($"Not found: {rel}");

        var maxBytes = 65536;
        if (arguments.TryGetProperty("max_bytes", out var mb) && mb.TryGetInt32(out var m))
            maxBytes = Math.Min(Math.Max(1, m), 2_000_000);

        var info = new FileInfo(filePath);
        await using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read,
            bufferSize: 81920, useAsync: true);
        var buffer = new byte[maxBytes];
        var read = await fs.ReadAsync(buffer.AsMemory(0, maxBytes), cancellationToken);
        var text = Encoding.UTF8.GetString(buffer.AsSpan(0, read));
        if (info.Length > read)
            text += "\n...[truncated]";
        return text;
    }

    private string SafeResolve(string userRelative)
    {
        var root = Path.GetFullPath(_allowedRootFull);
        var combined = Path.GetFullPath(Path.Combine(root, userRelative));
        var rootPrefix = root.EndsWith(Path.DirectorySeparatorChar) || root.EndsWith(Path.AltDirectorySeparatorChar)
            ? root
            : root + Path.DirectorySeparatorChar;

        var comparison = OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;

        if (!combined.Equals(root, comparison) && !combined.StartsWith(rootPrefix, comparison))
            throw new InvalidOperationException($"Path escapes allowed root: {userRelative}");

        return combined;
    }
}
