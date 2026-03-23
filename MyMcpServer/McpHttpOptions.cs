namespace MyMcpServer;

public class McpHttpOptions
{
    public const string SectionName = "McpHttp";

    /// <summary>
    /// If set, clients must send header <c>X-Api-Key</c> for paths under <c>/mcp</c>.
    /// Leave empty for local dev only.
    /// </summary>
    public string? ApiKey { get; set; }
}
