using Microsoft.EntityFrameworkCore;
using Doctor.Api.Domain;

namespace Doctor.Api.Infrastructure.Repositories;

/// <summary>
/// Write side: loads and stores doctor aggregates (with their specialties and availability) through EF Core.
/// </summary>
public sealed class DoctorRepository : IDoctorRepository
{
    private readonly DoctorDbContext _db;
    public DoctorRepository(DoctorDbContext db)
    {
        _db = db;
    }

    public Task<DoctorProfile?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return _db.Doctors
            .Include(d => d.Specialties).ThenInclude(s => s.Specialty)
            .Include(d => d.Availability)
            .FirstOrDefaultAsync(d => d.Id == id, ct);
    }

    public Task<DoctorProfile?> GetByUserIdAsync(Guid userId, CancellationToken ct = default)
    {
        return _db.Doctors
            .Include(d => d.Specialties).ThenInclude(s => s.Specialty)
            .Include(d => d.Availability)
            .FirstOrDefaultAsync(d => d.UserId == userId, ct);
    }

    public Task<bool> LicenseExistsAsync(
        string licenseNumber,
        CancellationToken ct = default,
        Guid? excludeDoctorId = null)
    {
        return _db.Doctors.AnyAsync(
            d => d.LicenseNumber == licenseNumber &&
                 (!excludeDoctorId.HasValue || d.Id != excludeDoctorId.Value), ct);
    }

    public async Task AddAsync(DoctorProfile doctor, CancellationToken ct = default)
    {
        await _db.Doctors.AddAsync(doctor, ct);
    }

    public void Update(DoctorProfile doctor)
    {
        // The aggregate was loaded by this DbContext, so it is already tracked and SaveChanges will find its changes.
        // Calling DbSet.Update() on it would mark new children (availability, specialties) as Modified -> HTTP 500.
        if (_db.Entry(doctor).State == Microsoft.EntityFrameworkCore.EntityState.Detached) _db.Doctors.Update(doctor);
    }

    public void Remove(DoctorProfile doctor)
    {
        _db.Doctors.Remove(doctor);
    }
}