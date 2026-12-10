namespace Notification.Api.Options;

/// <summary>
/// SMTP settings for the e-mail channel. The defaults point at a local development mail catcher on port 1025.
/// </summary>
public class EmailOptions
{
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 1025;
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
    public string From { get; set; } = "no-reply@medicare.local";
    public bool UseSsl { get; set; }
}