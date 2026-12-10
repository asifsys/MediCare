using MediCare.Common.Exceptions;
using MediCare.Common.Time;
using MediCare.SharedKernel;

namespace Notification.Api.Domain;

/// <summary>
/// One message for one user: title, body, category and an optional deep link into the app. It is the in-app
/// inbox entry; delivery on other channels is tracked separately in the delivery log.
/// </summary>
public class NotificationRecord : AggregateRoot
{
    public Guid UserId { get; private set; }
    public string Title { get; private set; } = default!;
    public string Body { get; private set; } = default!;
    public string Category { get; private set; } = "General";
    public string? DeepLink { get; private set; }
    public bool IsRead { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? ReadAt { get; private set; }

    private NotificationRecord() { }

    /// <summary>
    /// The only way to create a notification. A user, a title and a body are required; the category falls
    /// back to General.
    /// </summary>
    public static NotificationRecord Create(
        Guid userId, string title, string body, string category,
        string? deepLink, IClock clock)
    {
        // A notification must be for a known user and contain something to read.
        if (userId == Guid.Empty)
            throw new DomainException("UserId is required.");
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Title is required.");
        if (string.IsNullOrWhiteSpace(body))
            throw new DomainException("Body is required.");

        return new NotificationRecord
        {
            UserId = userId,
            Title = title.Trim(),
            Body = body.Trim(),
            Category = string.IsNullOrWhiteSpace(category) ? "General" : category.Trim(),
            DeepLink = deepLink?.Trim(),
            CreatedAt = clock.UtcNow
        };
    }

    /// <summary>
    /// Marks the notification read once; repeating it keeps the original read time.
    /// </summary>
    public void MarkRead(IClock clock)
    {
        // Idempotent: marking an already read notification keeps its original read time.
        if (IsRead) return;
        IsRead = true;
        ReadAt = clock.UtcNow;
    }
}