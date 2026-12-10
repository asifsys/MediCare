using MediCare.Common.Time;
using MediCare.SharedKernel;

namespace Appointment.Api.Domain;

/// <summary>
/// Audit trail entry: who changed an appointment from one status to another, when and why. It is created only
/// by the appointment itself, so no status change can skip the log.
/// </summary>
public class AppointmentStatusHistory : Entity
{
    public Guid AppointmentId { get; private set; }
    public AppointmentStatus? FromStatus { get; private set; }
    public AppointmentStatus ToStatus { get; private set; }
    public Guid ChangedBy { get; private set; }
    public string? Note { get; private set; }
    public DateTime ChangedAt { get; private set; }

    private AppointmentStatusHistory() { }

    internal static AppointmentStatusHistory Create(
        Guid appointmentId, AppointmentStatus? from, AppointmentStatus to,
        Guid changedBy, string? note, IClock clock)
    {
        return new()
        {
            AppointmentId = appointmentId,
            FromStatus = from,
            ToStatus = to,
            ChangedBy = changedBy,
            Note = note,
            ChangedAt = clock.UtcNow
        };
    }
}