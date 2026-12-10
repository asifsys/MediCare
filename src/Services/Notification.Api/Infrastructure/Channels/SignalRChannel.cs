using Microsoft.AspNetCore.SignalR;
using Notification.Api.Hubs;

namespace Notification.Api.Infrastructure.Channels;

/// <summary>
/// Delivers a notification in-app by pushing it to the user's SignalR group, which reaches every browser tab
/// the user has open.
/// </summary>
public sealed class SignalRChannel : INotificationChannel
{
    private readonly IHubContext<NotificationsHub> _hub;
    public SignalRChannel(IHubContext<NotificationsHub> hub)
    {
        _hub = hub;
    }
    public string Name
    {
        get
        {
            return "InApp";
        }
    }

    public Task SendAsync(
        Guid userId, string title, string body, CancellationToken ct = default)
    {
        // Send to the user's group (see the hub), so only that user's browsers receive it.
        return _hub.Clients.Group($"user:{userId}").SendAsync("notification",
            new
            {
                title,
                body,
                at = DateTime.UtcNow
            }, ct);
    }
}