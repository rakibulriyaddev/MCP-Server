namespace ChatApp.Settings;

public class AiSettings
{
    public string Provider { get; set; } = "anthropic";
    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = "claude-sonnet-4-20250514";
}
