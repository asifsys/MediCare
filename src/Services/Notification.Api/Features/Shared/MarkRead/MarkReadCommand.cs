using MediatR;

namespace Notification.Api.Features.MarkRead;

/// <summary>
/// Request to mark one notification as read.
/// </summary>
public sealed record MarkReadCommand(Guid NotificationId, Guid UserId) : IRequest;

/// <summary>
/// Request to mark all of a user's notifications as read.
/// </summary>
public sealed record MarkAllReadCommand(Guid UserId) : IRequest<int>;