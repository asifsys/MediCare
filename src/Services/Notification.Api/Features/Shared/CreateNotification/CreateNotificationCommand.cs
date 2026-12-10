using MediatR;

namespace Notification.Api.Features.Shared.CreateNotification;

/// <summary>
/// Request to create a notification for a user and deliver it on all channels. It is sent by the event
/// consumers.
/// </summary>
public sealed record CreateNotificationCommand(
    Guid UserId,
    string Title,
    string Body,
    string Category,
    string? DeepLink) : IRequest<Guid>;