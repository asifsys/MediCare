namespace Telemedicine.Api.Options;

/// <summary>
/// Video settings from configuration: provider, Twilio credentials, how long a session token should live and
/// whether recording is allowed. Credentials must come from user-secrets or environment variables, never from
/// source control.
/// </summary>
public class VideoOptions
{
    public const string SectionName = "Video";

    public string Provider { get; set; } = "Twilio";
    public string AccountSid { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public string ApiSecret { get; set; } = string.Empty;
    public int SessionTtlMinutes { get; set; } = 120;
    public bool EnableRecording { get; set; }
}