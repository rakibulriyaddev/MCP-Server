namespace MyMcpServer;

public class FilesystemSettings
{
    public const string SectionName = "Filesystem";

    /// <summary>All filesystem tool paths resolve under this directory. Empty = current working directory.</summary>
    public string AllowedRoot { get; set; } = string.Empty;
}
