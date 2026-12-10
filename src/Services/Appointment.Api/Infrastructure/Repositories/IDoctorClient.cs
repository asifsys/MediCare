using Appointment.Api.Features.Shared;

namespace Appointment.Api.Infrastructure.Clients;

/// <summary>
/// Contract for asking Doctor.Api about a doctor, so Appointment code does not depend on HTTP details.
/// </summary>
public interface IDoctorClient
{
    Task<DoctorInfoDto?> GetDoctorAsync(Guid doctorId, CancellationToken ct = default);
}