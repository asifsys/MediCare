using Notification.Api.Features.Shared;

namespace Notification.Api.Infrastructure.Repositories;

/// <summary>
/// Contract for read-only notification queries, kept apart from the write repository.
/// </summary>
public interface INotificationReadRepository
{
    Task<PagedResult<NotificationDto>> GetForUserAsync(
        Guid userId, bool unreadOnly, int page, int size, CancellationToken ct = default);
    Task<int> GetUnreadCountAsync(Guid userId, CancellationToken ct = default);
}