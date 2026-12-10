using MediCare.Common.Exceptions;
using MediCare.Common.Time;
using MediCare.SharedKernel;

namespace Telemedicine.Api.Domain;

/// <summary>
/// Life cycle of a video session: Created, Active, Ended or Cancelled.
/// </summary>
public enum SessionStatus
{
    Created = 0,
    Active = 1,
    Ended = 2,
    Cancelled = 3
}

/// <summary>
/// Aggregate root for one video consultation tied to one appointment. It owns the room name, who the two
/// participants are, the provider and the recording settings, and guards the legal status changes.
/// </summary>
public class TelemedSession : AggregateRoot
{
    public Guid AppointmentId { get; private set; }
    public string RoomName { get; private set; } = default!;
    public Guid PatientId { get; private set; }
    public Guid DoctorId { get; private set; }
    public SessionStatus Status { get; private set; } = SessionStatus.Created;
    public string Provider { get; private set; } = default!;
    public string? RecordingUrl { get; private set; }
    public bool RecordingEnabled { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? StartedAt { get; private set; }
    public DateTime? EndedAt { get; private set; }

    private TelemedSession() { }   // EF Core

    /// <summary>
    /// The only way to create a session. It needs the appointment, both participants and a provider.
    /// </summary>
    public static TelemedSession Create(
        Guid appointmentId,
        Guid patientId,
        Guid doctorId,
        string provider,
        bool recordingEnabled,
        IClock clock)
    {
        if (appointmentId == Guid.Empty)
            throw new DomainException("AppointmentId is required.");
        if (patientId == Guid.Empty)
            throw new DomainException("PatientId is required.");
        if (doctorId == Guid.Empty)
            throw new DomainException("DoctorId is required.");
        if (string.IsNullOrWhiteSpace(provider))
            throw new DomainException("Video provider is required.");

        return new TelemedSession
        {
            AppointmentId = appointmentId,
            // One predictable room per appointment, so the patient and doctor always end up in the same room.
            RoomName = $"mc-{appointmentId:N}",
            PatientId = patientId,
            DoctorId = doctorId,
            Provider = provider,
            RecordingEnabled = recordingEnabled,
            CreatedAt = clock.UtcNow
        };
    }

    /// <summary>
    /// Marks the session active. Starting again while active is allowed (a participant rejoining), but an
    /// ended or cancelled session cannot be restarted.
    /// </summary>
    public void Start(IClock clock)
    {
        if (Status == SessionStatus.Ended)
            throw new DomainException("Session has already ended.");
        if (Status == SessionStatus.Cancelled)
            throw new DomainException("Session was cancelled.");

        Status = SessionStatus.Active;
        // Keep the first start time, so rejoining after a dropped connection does not reset when the
        // consultation began.
        if (StartedAt is null) StartedAt = clock.UtcNow;
    }

    /// <summary>
    /// Ends the session and raises an event. Ending twice is harmless.
    /// </summary>
    public void End(IClock clock)
    {
        if (Status == SessionStatus.Ended) return;

        Status = SessionStatus.Ended;
        EndedAt = clock.UtcNow;

        AddDomainEvent(new SessionEndedDomainEvent(Id, AppointmentId));
    }

    /// <summary>
    /// Cancels a session that has not ended, for example when its appointment is cancelled.
    /// </summary>
    public void Cancel(IClock clock)
    {
        if (Status == SessionStatus.Ended)
            throw new DomainException("Cannot cancel an ended session.");

        Status = SessionStatus.Cancelled;
        EndedAt = clock.UtcNow;
    }

    /// <summary>
    /// Stores the recording address once a recording exists.
    /// </summary>
    public void SetRecording(string recordingUrl)
    {
        if (string.IsNullOrWhiteSpace(recordingUrl))
            throw new DomainException("Recording URL cannot be empty.");
        RecordingUrl = recordingUrl;
    }
}

/// <summary>
/// Fact: a session ended. It is raised on the aggregate but nothing dispatches it yet.
/// </summary>
public sealed record SessionEndedDomainEvent(
    Guid SessionId, Guid AppointmentId) : IDomainEvent;