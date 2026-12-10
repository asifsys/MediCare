namespace Notification.Api.Options;

/// <summary>
/// Settings for a future SMS provider. The default provider is a no-op.
/// </summary>
public class SmsOptions
{
    public string Provider { get; set; } = "Noop";
    public string AccountSid { get; set; } = "";
    public string AuthToken { get; set; } = "";
    public string FromNumber { get; set; } = "";
}