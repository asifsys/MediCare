using Microsoft.EntityFrameworkCore;
using Notification.Api.Domain;

namespace Notification.Api.Infrastructure.Repositories;

/// <summary>
/// Write side for notifications, delivery logs and the bulk read update.
/// </summary>
public sealed class NotificationRepository : INotificationRepository
{
    private readonly NotificationDbContext _db;
    public NotificationRepository(NotificationDbContext db)
    {
        _db = db;
    }

    public Task<NotificationRecord?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return _db.Notifications.FirstOrDefaultAsync(n => n.Id == id, ct);
    }

    public async Task AddAsync(NotificationRecord notification, CancellationToken ct = default)
    {
        await _db.Notifications.AddAsync(notification, ct);
    }

    public void AddDeliveryLog(DeliveryLog log)
    {
        _db.DeliveryLogs.Add(log);
    }

    public Task<int> MarkAllReadAsync(Guid userId, CancellationToken ct = default)
    {
        return _db.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            // One bulk UPDATE in the database instead of loading every notification into memory and saving
            // them one by one.
            .ExecuteUpdateAsync(s => s
                .SetProperty(n => n.IsRead, true)
                .SetProperty(n => n.ReadAt, DateTime.UtcNow), ct);
    }
}