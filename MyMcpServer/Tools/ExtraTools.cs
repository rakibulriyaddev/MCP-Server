using System.ComponentModel;
using System.Text;
using ModelContextProtocol.Server;

namespace MyMcpServer.Tools;

/// <summary>Additional example tools — add more <see cref="McpServerToolType"/> classes in this folder.</summary>
[McpServerToolType]
public static class ExtraTools
{
    [McpServerTool]
    [Description("Returns a new random GUID (format D).")]
    public static string NewGuid() => Guid.NewGuid().ToString("D");

    [McpServerTool]
    [Description("Encodes UTF-8 text to a Base64 string.")]
    public static string Base64Encode(
        [Description("Plain text to encode")] string text) =>
        Convert.ToBase64String(Encoding.UTF8.GetBytes(text ?? string.Empty));

    [McpServerTool]
    [Description("Returns how many whitespace-separated tokens are in the text.")]
    public static string WordCount(
        [Description("Input text")] string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return "0";
        return text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length.ToString();
    }
}
