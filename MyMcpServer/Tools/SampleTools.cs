using System.ComponentModel;
using System.Globalization;
using ModelContextProtocol.Server;

namespace MyMcpServer.Tools;

[McpServerToolType]
public static class SampleTools
{
    [McpServerTool]
    [Description("Echoes the message back. Use this to verify the server is wired correctly.")]
    public static string Echo(string message) =>
        string.IsNullOrEmpty(message) ? "(empty message)" : message;

    [McpServerTool]
    [Description("Returns the sum of two numbers.")]
    public static string Add(
        [Description("First operand")] double a,
        [Description("Second operand")] double b)
    {
        var sum = a + b;
        return sum.ToString(CultureInfo.InvariantCulture);
    }

    [McpServerTool]
    [Description("Returns the current UTC date and time in ISO 8601 format.")]
    public static string GetUtcTime() =>
        DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
}
