namespace Telemedicine.Api.Infrastructure.Clients;

/// <summary>
/// Contract for looking up an appointment, so handlers do not depend on HTTP details.
/// </summary>
public interface IAppointmentClient
{
    Task<AppointmentInfoDto?> GetAsync(Guid id, CancellationToken ct = default);
}

/// <summary>
/// The few appointment fields this service needs: participants, status, type and time.
/// </summary>
public sealed record AppointmentInfoDto(
    Guid Id,
    Guid PatientId,
    Guid DoctorId,
    string Status,
    string Type,
    DateTime ScheduledAtUtc);