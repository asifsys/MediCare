
using Microsoft.EntityFrameworkCore;
using Patient.Api.Domain;

namespace Patient.Api.Infrastructure.Repositories;

/// <summary>
/// Write side: loads and stores patient aggregates, always together with their history and allergies, through
/// EF Core.
/// </summary>
public sealed class PatientRepository : IPatientRepository
{
    private readonly PatientDbContext _db;

    public PatientRepository(PatientDbContext db)
    {
        _db = db;
    }

    public Task<PatientProfile?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        // Always load the history and allergies with the patient, because the aggregate must be complete to
        // enforce its rules.
        return _db.Patients
            .Include(p => p.MedicalHistory)
            .Include(p => p.Allergies)
            .FirstOrDefaultAsync(p => p.Id == id, ct);
    }

    public Task<PatientProfile?> GetByUserIdAsync(Guid userId, CancellationToken ct = default)
    {
        return _db.Patients
            .Include(p => p.MedicalHistory)
            .Include(p => p.Allergies)
            .FirstOrDefaultAsync(p => p.UserId == userId, ct);
    }

    public async Task AddAsync(PatientProfile patient, CancellationToken ct = default)
    {
        await _db.Patients.AddAsync(patient, ct);
    }

    public void Update(PatientProfile patient)
    {
        // Already tracked when loaded through this context; re-attaching would break newly added allergies/history.
        if (_db.Entry(patient).State == Microsoft.EntityFrameworkCore.EntityState.Detached) _db.Patients.Update(patient);
    }
}
