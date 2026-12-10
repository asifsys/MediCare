using Appointment.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Appointment.Api.Infrastructure.Repositories;

/// <summary>EF Core write repository for appointment aggregates.</summary>
public sealed class AppointmentRepository : IAppointmentRepository
{
    private readonly AppointmentDbContext _db;

    public AppointmentRepository(AppointmentDbContext db) => _db = db;

    public Task<AppointmentRecord?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        _db.Appointments
            .Include(a => a.StatusHistory)
            .FirstOrDefaultAsync(a => a.Id == id, ct);

    public Task<bool> SlotTakenAsync(Guid doctorId, DateTime atUtc, CancellationToken ct = default) =>
        _db.Appointments.AnyAsync(a =>
            a.DoctorId == doctorId &&
            a.ScheduledAtUtc == atUtc &&
            a.Status != AppointmentStatus.Cancelled, ct);

    /// <summary>
    /// Detects interval overlap: existing start &lt; requested end AND existing end &gt; requested start.
    /// Cancelled appointments do not occupy time. SQL Server's EF provider translates AddMinutes.
    /// </summary>
    public Task<bool> HasOverlappingAppointmentAsync(
        Guid doctorId,
        DateTime requestedStartUtc,
        DateTime requestedEndUtc,
        Guid? excludeAppointmentId = null,
        CancellationToken ct = default)
    {
        return _db.Appointments.AnyAsync(a =>
            a.DoctorId == doctorId &&
            a.Status != AppointmentStatus.Cancelled &&
            (!excludeAppointmentId.HasValue || a.Id != excludeAppointmentId.Value) &&
            a.ScheduledAtUtc < requestedEndUtc &&
            a.ScheduledAtUtc.AddMinutes(a.DurationMinutes) > requestedStartUtc,
            ct);
    }

    public Task AddAsync(AppointmentRecord appt, CancellationToken ct = default)
    {
        return _db.Appointments.AddAsync(appt, ct).AsTask();

    }

    public void Update(AppointmentRecord appt)
    {
         _db.Appointments.Update(appt);
    }
}
