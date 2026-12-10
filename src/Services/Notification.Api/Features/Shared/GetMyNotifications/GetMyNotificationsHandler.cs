using MediatR;
using Notification.Api.Infrastructure.Repositories;

namespace Notification.Api.Features.GetMyNotifications;

/// <summary>
/// Read-only: returns a page of the user's notifications together with their unread count, which the UI shows
/// as a badge.
/// </summary>
public sealed class GetMyNotificationsHandler
    : IRequestHandler<GetMyNotificationsQuery, NotificationPageResult>
{
    private readonly INotificationReadRepository _read;
    public GetMyNotificationsHandler(INotificationReadRepository read)
    {
        _read = read;
    }

    public async Task<NotificationPageResult> Handle(
        GetMyNotificationsQuery q, CancellationToken ct)
    {
        var page = await _read.GetForUserAsync(q.UserId, q.UnreadOnly, q.Page, q.Size, ct);
        var unread = await _read.GetUnreadCountAsync(q.UserId, ct);

        return new NotificationPageResult(page.Items, page.Total, page.Page, page.Size, unread);
    }
}