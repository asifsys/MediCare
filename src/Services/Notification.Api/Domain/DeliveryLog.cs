using MediCare.SharedKernel;
using Twilio.TwiML.Voice;

namespace Notification.Api.Domain;

/// <summary>
/// Audit record of one delivery attempt of a notification on one channel (in-app, e-mail, SMS): whether it
/// was sent or failed and why. It lets support answer 'did the patient get the message?'.
/// </summary>
public class DeliveryLog : Entity
{
    public Guid NotificationId { get; private set; }
    public string Channel { get; private set; } = default!;   // Email | Sms | InApp
    public string Status { get; private set; } = default!;    // Sent | Failed
    public string? Error { get; private set; }
    public DateTime? SentAt { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

    private DeliveryLog() { }

    /// <summary>
    /// Records a successful delivery on a channel.
    /// </summary>
    public static DeliveryLog Sent(Guid notificationId, string channel)
    {
        return new()
        {
            NotificationId = notificationId,
            Channel = channel,
            Status = "Sent",
            SentAt = DateTime.UtcNow
        };
    }

    /// <summary>
    /// Records a failed delivery together with the error, for troubleshooting.
    /// </summary>
    public static DeliveryLog Failed(Guid notificationId, string channel, string error)
    {
        return new()
        {
            NotificationId = notificationId,
            Channel = channel,
            Status = "Failed",
            Error = error
        };
    }
}