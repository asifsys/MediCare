namespace Notification.Api.Infrastructure.Channels;

/// <summary>
/// Stand-in SMS channel that only logs. It keeps the delivery pipeline complete until a real SMS provider is
/// connected.
/// </summary>
public sealed class NoopSmsChannel : INotificationChannel
{
    private readonly ILogger<NoopSmsChannel> _log;
    public NoopSmsChannel(ILogger<NoopSmsChannel> log)
    {
        _log = log;
    }
    public string Name
    {
        get
        {
            return "Sms";
        }
    }

    public Task SendAsync(
        Guid userId, string title, string body, CancellationToken ct = default)
    {
        _log.LogInformation("[SMS-Noop] to {User}: {Title}", userId, title);
        return Task.CompletedTask;
    }
}