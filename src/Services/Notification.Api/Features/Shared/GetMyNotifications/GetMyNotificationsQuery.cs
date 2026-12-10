using MediatR;
using Notification.Api.Features.Shared;

namespace Notification.Api.Features.GetMyNotifications;

/// <summary>
/// Query for the signed-in user's notifications, optionally unread only.
/// </summary>
public sealed record GetMyNotificationsQuery(
    Guid UserId,
    bool UnreadOnly,
    int Page,
    int Size) : IRequest<NotificationPageResult>;

/// <summary>
/// A page of notifications plus the total unread count.
/// </summary>
public sealed record NotificationPageResult(
    IReadOnlyList<NotificationDto> Items,
    int Total,
    int Page,
    int Size,
    int UnreadCount);