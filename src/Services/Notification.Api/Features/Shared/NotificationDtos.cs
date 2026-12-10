namespace Notification.Api.Features.Shared;

/// <summary>
/// One page of results plus the total count, so the UI can build pagination without a second request.
/// </summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int Size);

/// <summary>
/// A notification as shown to the client.
/// </summary>
public sealed class NotificationDto
{
    public Guid Id { get; init; }
    public Guid UserId { get; init; }
    public string Title { get; init; } = default!;
    public string Body { get; init; } = default!;
    public string Category { get; init; } = default!;
    public string? DeepLink { get; init; }
    public bool IsRead { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? ReadAt { get; init; }
}