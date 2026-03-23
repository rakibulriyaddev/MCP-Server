namespace ChatApp.Settings;

public class McpServerSettings
{
    /// <summary><c>Http</c> — <c>POST {BaseUrl}/invoke</c>. <c>Stdio</c> — spawn <see cref="Stdio"/> process and MCP over stdin/stdout.</summary>
    public string Transport { get; set; } = "Http";

    /// <summary>Base URL of MyMcpServer in HTTP mode (no trailing path), e.g. http://localhost:5084</summary>
    public string BaseUrl { get; set; } = "http://localhost:5084";

    /// <summary>Optional; must match MyMcpServer <c>McpHttp:ApiKey</c> when the server requires it.</summary>
    public string? ApiKey { get; set; }

    /// <summary>Used when <see cref="Transport"/> is <c>Stdio</c>.</summary>
    public McpStdioSettings Stdio { get; set; } = new();
}

public class McpStdioSettings
{
    /// <summary>Executable to run (e.g. <c>dotnet</c> or path to published <c>MyMcpServer</c>).</summary>
    public string Command { get; set; } = "dotnet";

    /// <summary>Arguments passed to <see cref="Command"/> (same idea as <c>.cursor/mcp.json</c>).</summary>
    public string[] Arguments { get; set; } =
        ["run", "--project", "../MyMcpServer/MyMcpServer.csproj", "--no-launch-profile"];

    /// <summary>
    /// Working directory for the child process. Empty = <see cref="Microsoft.Extensions.Hosting.IHostEnvironment.ContentRootPath"/> (usually <c>backend/</c>).
    /// </summary>
    public string? WorkingDirectory { get; set; }
}
