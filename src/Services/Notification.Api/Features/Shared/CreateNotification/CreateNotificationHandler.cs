using MediatR;
using MediCare.Common.Time;
using Notification.Api.Domain;
using Notification.Api.Infrastructure.Channels;
using Notification.Api.Infrastructure.Repositories;

namespace Notification.Api.Features.Shared.CreateNotification;

/// <summary>
/// Stores the notification, then delivers it on every registered channel. A failure on one channel is logged
/// and does not stop the others, so a broken SMTP server cannot block the in-app message.
/// </summary>
public sealed class CreateNotificationHandler
    : IRequestHandler<CreateNotificationCommand, Guid>
{
    private readonly INotificationRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;
    private readonly IEnumerable<INotificationChannel> _channels;
    private readonly ILogger<CreateNotificationHandler> _log;

    public CreateNotificationHandler(
        INotificationRepository repo,
        IUnitOfWork uow,
        IClock clock,
        IEnumerable<INotificationChannel> channels,
        ILogger<CreateNotificationHandler> log)
    {
        (_repo, _uow, _clock, _channels, _log) = (repo, uow, clock, channels, log);
    }

    public async Task<Guid> Handle(CreateNotificationCommand cmd, CancellationToken ct)
    {
        var notification = NotificationRecord.Create(
            cmd.UserId, cmd.Title, cmd.Body, cmd.Category, cmd.DeepLink, _clock);

        // Store the notification first so it is in the user's inbox even if every delivery channel fails.
        await _repo.AddAsync(notification, ct);
        await _uow.SaveChangesAsync(ct);

        // Fan out to all registered channels
        // Send on every registered channel one by one. Each outcome, success or failure, is written to the
        // delivery log.
        foreach (var ch in _channels)
        {
            try
            {
                await ch.SendAsync(cmd.UserId, cmd.Title, cmd.Body, ct);
                _repo.AddDeliveryLog(DeliveryLog.Sent(notification.Id, ch.Name));
            }
            // A failing channel must not stop the others or fail the whole request: log it, record the
            // failure and carry on.
            catch (Exception ex)
            {
                _log.LogWarning(ex, "Channel {Channel} failed for notification {Id}",
                    ch.Name, notification.Id);
                _repo.AddDeliveryLog(DeliveryLog.Failed(notification.Id, ch.Name, ex.Message));
            }
        }

        await _uow.SaveChangesAsync(ct);
        return notification.Id;
    }
}