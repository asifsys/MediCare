namespace Notification.Api.Infrastructure.Channels;

/// <summary>
/// One way of delivering a notification (in-app, e-mail, SMS). The handler receives all registered channels,
/// so adding a new one means writing a class and registering it, with no change to the business logic.
/// </summary>
public interface INotificationChannel
{
    string Name { get; }
    Task SendAsync(Guid userId, string title, string body, CancellationToken ct = default);
}