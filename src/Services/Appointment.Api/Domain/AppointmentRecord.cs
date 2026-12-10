using MediCare.Common.Exceptions;
using MediCare.Common.Time;
using MediCare.SharedKernel;

namespace Appointment.Api.Domain;

/// <summary>
/// Life cycle of an appointment: Pending (booked, awaiting confirmation or payment), Confirmed, InProgress,
/// Completed, Cancelled or NoShow. Keeping it an enum makes every allowed state explicit.
/// </summary>
public enum AppointmentStatus
{
    Pending = 0,
    Confirmed = 1,
    InProgress = 2,
    Completed = 3,
    Cancelled = 4,
    NoShow = 5
}

/// <summary>
/// Whether the visit happens in person or as a video consultation (video visits use the Telemedicine
/// service).
/// </summary>
public enum AppointmentType
{
    InPerson = 1,
    Video = 2
}

/// <summary>
/// Aggregate root for one booked visit. All changes go through its methods (Book, Confirm, Cancel,
/// Reschedule) so the business rules cannot be bypassed and every status change is written to the history.
/// </summary>
public class AppointmentRecord : AggregateRoot
{
    public string AppointmentNo { get; private set; } = default!;
    public Guid PatientId { get; private set; }
    public string PatientFullName { get; set; } = default!;
    public Guid DoctorId { get; private set; }
    public string DoctorNameSnapshot { get; private set; } = default!;
    public DateTime ScheduledAtUtc { get; private set; }
    public int DurationMinutes { get; private set; }
    public AppointmentType Type { get; private set; }
    public AppointmentStatus Status { get; private set; } = AppointmentStatus.Pending;
    public string? Reason { get; private set; }
    public string? Notes { get; private set; }
    public decimal ConsultationFee { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private readonly List<AppointmentStatusHistory> _statusHistory = [];
    public IReadOnlyList<AppointmentStatusHistory> StatusHistory
    {
        get
        {
            return [.. _statusHistory];
        }
    }

    private AppointmentRecord() { }

    /// <summary>
    /// The only way to create an appointment. It enforces the booking rules (valid people, future time,
    /// sensible duration and fee) and starts the appointment as Pending.
    /// </summary>
    public static AppointmentRecord Book(
        Guid patientId,
        string patientFullName,
        Guid doctorId,
        string doctorNameSnapshot,
        DateTime scheduledAtUtc,
        int durationMinutes,
        AppointmentType type,
        string? reason,
        decimal consultationFee,
        IClock clock)
    {
        // Business rules are enforced here in the domain, so no code path can create an invalid appointment.
        if (patientId == Guid.Empty) throw new DomainException("Patient is required.");
        if (doctorId == Guid.Empty) throw new DomainException("Doctor is required.");
        // Appointments cannot be booked in the past.
        if (scheduledAtUtc <= clock.UtcNow)
            throw new DomainException("Appointment must be scheduled in the future.");
        // Sensible bounds for a consultation: 5 minutes to 4 hours.
        if (durationMinutes is < 5 or > 240)
            throw new DomainException("Duration must be between 5 and 240 minutes.");
        if (consultationFee < 0)
            throw new DomainException("Fee cannot be negative.");

        var appt = new AppointmentRecord
        {
            // Human-friendly reference (date plus random suffix) that patients can quote to support. The Guid
            // Id stays internal.
            AppointmentNo = $"APT-{clock.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}",
            PatientId = patientId,
            PatientFullName = patientFullName,
            DoctorId = doctorId,
            DoctorNameSnapshot = doctorNameSnapshot,
            ScheduledAtUtc = scheduledAtUtc,
            DurationMinutes = durationMinutes,
            Type = type,
            Reason = reason?.Trim(),
            ConsultationFee = consultationFee,
            Status = AppointmentStatus.Pending,
            CreatedAt = clock.UtcNow,
            UpdatedAt = clock.UtcNow
        };

        // Record the first status in the audit trail: who booked it and when.
        appt._statusHistory.Add(AppointmentStatusHistory.Create(
            appt.Id, null, AppointmentStatus.Pending, patientId, "Booked", clock));

        // Raise a 'booked' event. NOTE: events are collected on the aggregate but nothing dispatches them
        // yet.
        appt.AddDomainEvent(new AppointmentBookedDomainEvent(
            appt.Id, appt.PatientId, appt.DoctorId, appt.ScheduledAtUtc));

        return appt;
    }

    /// <summary>
    /// Moves a Pending appointment to Confirmed.
    /// </summary>
    public void Confirm(Guid actorId, IClock clock)
    {
        // Only a pending appointment can be confirmed; this stops completed or cancelled ones from being
        // revived.
        if (Status != AppointmentStatus.Pending)
            throw new DomainException("Only pending appointments can be confirmed.");
        TransitionTo(AppointmentStatus.Confirmed, actorId, "Confirmed by doctor", clock);
    }

    /// <summary>
    /// A doctor begins the visit (physical or virtual). A Pending appointment is confirmed implicitly: if the
    /// doctor is already examining the patient, requiring a separate Confirm click would only be friction.
    /// Calling it again on an InProgress appointment is a no-op, so reopening an examination is safe.
    /// </summary>
    public void Start(Guid actorId, IClock clock)
    {
        if (Status == AppointmentStatus.InProgress) return;
        if (Status is AppointmentStatus.Completed or AppointmentStatus.Cancelled or AppointmentStatus.NoShow)
            throw new DomainException($"A {Status} appointment cannot be started.");
        if (Status == AppointmentStatus.Pending)
            TransitionTo(AppointmentStatus.Confirmed, actorId, "Confirmed when the examination started", clock);
        TransitionTo(AppointmentStatus.InProgress, actorId, "Examination started", clock);
    }

    /// <summary>
    /// Marks the visit finished. Called when the examination is finalised (QA-approved and paid). Idempotent.
    /// </summary>
    public void Complete(Guid actorId, IClock clock)
    {
        if (Status == AppointmentStatus.Completed) return;
        if (Status is AppointmentStatus.Cancelled or AppointmentStatus.NoShow)
            throw new DomainException($"A {Status} appointment cannot be completed.");
        TransitionTo(AppointmentStatus.Completed, actorId, "Examination finalised", clock);
    }

    /// <summary>
    /// Cancels an appointment that is not already finished or cancelled and raises a cancellation event.
    /// </summary>
    public void Cancel(Guid actorId, string reason, IClock clock)
    {
        // Finished and cancelled appointments are final and cannot be cancelled again.
        if (Status is AppointmentStatus.Completed or AppointmentStatus.Cancelled)
            throw new DomainException("This appointment cannot be cancelled.");
        TransitionTo(AppointmentStatus.Cancelled, actorId, reason, clock);
        // Raise a cancellation event, for example so notifications or refunds can follow.
        AddDomainEvent(new AppointmentCancelledDomainEvent(Id, PatientId, DoctorId, reason));
    }

    /// <summary>
    /// Moves an open appointment to a new future time and records the change.
    /// </summary>
    public void Reschedule(DateTime newWhenUtc, Guid actorId, IClock clock)
    {
        // Closed appointments cannot be moved to a new time.
        if (Status is AppointmentStatus.Completed or AppointmentStatus.Cancelled)
            throw new DomainException("This appointment cannot be rescheduled.");
        // The new time must also be in the future.
        if (newWhenUtc <= clock.UtcNow)
            throw new DomainException("New time must be in the future.");

        ScheduledAtUtc = newWhenUtc;
        UpdatedAt = clock.UtcNow;
        // The status stays the same, but the move is still written to the history so there is a record of who
        // moved it and to when.
        TransitionTo(Status, actorId, $"Rescheduled to {newWhenUtc:O}", clock);
        AddDomainEvent(new AppointmentRescheduledDomainEvent(Id, newWhenUtc));
    }

    /// <summary>
    /// Updates the clinical or administrative notes on the appointment.
    /// </summary>
    public void UpdateNotes(string? notes, IClock clock)
    {
        Notes = notes?.Trim();
        UpdatedAt = clock.UtcNow;
    }

    /// <summary>
    /// Single place that changes the status and writes the audit entry, so no transition can skip the
    /// history.
    /// </summary>
    private void TransitionTo(
        AppointmentStatus newStatus, Guid actorId, string note, IClock clock)
    {
        var from = Status;
        Status = newStatus;
        UpdatedAt = clock.UtcNow;
        _statusHistory.Add(AppointmentStatusHistory.Create(
            Id, from, newStatus, actorId, note, clock));
    }
}

/// <summary>
/// Fact: an appointment was booked. Raised so other parts of the system can react, for example by notifying
/// the doctor.
/// </summary>
public sealed record AppointmentBookedDomainEvent(
    Guid AppointmentId, Guid PatientId, Guid DoctorId, DateTime ScheduledAtUtc) : IDomainEvent;

/// <summary>
/// Fact: an appointment was cancelled, with the reason, for example so a refund or notification can follow.
/// </summary>
public sealed record AppointmentCancelledDomainEvent(
    Guid AppointmentId, Guid PatientId, Guid DoctorId, string Reason) : IDomainEvent;

/// <summary>
/// Fact: an appointment moved to a new time.
/// </summary>
public sealed record AppointmentRescheduledDomainEvent(
    Guid AppointmentId, DateTime NewScheduledAtUtc) : IDomainEvent;