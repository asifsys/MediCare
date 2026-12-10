using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using Notification.Api.Options;

namespace Notification.Api.Infrastructure.Channels;

/// <summary>
/// Delivers a notification by e-mail through SMTP. NOTE: the recipient address is a placeholder because this
/// service does not look up users' real e-mail addresses yet.
/// </summary>
public sealed class EmailChannel : INotificationChannel
{
    private readonly EmailOptions _opts;
    private readonly ILogger<EmailChannel> _log;

    public EmailChannel(IOptions<EmailOptions> opts, ILogger<EmailChannel> log)
    {
        (_opts, _log) = (opts.Value, log);
    }

    public string Name
    {
        get
        {
            return "Email";
        }
    }

    public async Task SendAsync(
        Guid userId, string title, string body, CancellationToken ct = default)
    {
        // Replace with a real email lookup from a users cache / Identity API in production.
        // Placeholder: every e-mail goes to a made-up address. A real implementation must look up the user's
        // e-mail (for example from Identity).
        var toAddress = $"{userId}@placeholder.local";

        var message = new MimeMessage();
        message.From.Add(MailboxAddress.Parse(_opts.From));
        message.To.Add(MailboxAddress.Parse(toAddress));
        message.Subject = title;
        message.Body = new TextPart("plain") { Text = body };

        // A new SMTP connection per message keeps the code simple; a high-volume system would reuse
        // connections.
        using var client = new SmtpClient();
        await client.ConnectAsync(
            _opts.Host, _opts.Port,
            _opts.UseSsl ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.None,
            ct);

        if (!string.IsNullOrEmpty(_opts.Username))
            await client.AuthenticateAsync(_opts.Username, _opts.Password, ct);

        await client.SendAsync(message, ct);
        await client.DisconnectAsync(true, ct);

        _log.LogInformation("Email sent to {To}: {Title}", toAddress, title);
    }
}