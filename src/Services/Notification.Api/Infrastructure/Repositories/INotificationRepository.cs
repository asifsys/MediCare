using Notification.Api.Domain;

namespace Notification.Api.Infrastructure.Repositories;

/// <summary>
/// Contract for storing notifications and delivery logs and for bulk 'mark all read'.
/// </summary>
public interface INotificationRepository
{
    Task<NotificationRecord?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(NotificationRecord notification, CancellationToken ct = default);
    void AddDeliveryLog(DeliveryLog log);
    Task<int> MarkAllReadAsync(Guid userId, CancellationToken ct = default);
}