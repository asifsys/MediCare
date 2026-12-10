using Appointment.Api.Domain;

namespace Appointment.Api.Infrastructure.Repositories;

/// <summary>
/// Contract for loading and saving appointment aggregates. Handlers depend on it rather than on EF Core,
/// which keeps them testable.
/// </summary>

public interface IAppointmentRepository
{
    Task<AppointmentRecord?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<bool> SlotTakenAsync(Guid doctorId, DateTime atUtc, CancellationToken ct = default);
    Task<bool> HasOverlappingAppointmentAsync(
        Guid doctorId, DateTime requestedStartUtc, DateTime requestedEndUtc,
        Guid? excludeAppointmentId = null, CancellationToken ct = default);
    Task AddAsync(AppointmentRecord appt, CancellationToken ct = default);
    void Update(AppointmentRecord appt);
}
