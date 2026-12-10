using Doctor.Api.Domain;

namespace Doctor.Api.Infrastructure.Repositories;

/// <summary>
/// Contract for loading and saving doctor aggregates. Handlers depend on it rather than on EF Core, which
/// keeps them testable.
/// </summary>
public interface IDoctorRepository
{
    Task<DoctorProfile?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<DoctorProfile?> GetByUserIdAsync(Guid userId, CancellationToken ct = default);
    Task<bool> LicenseExistsAsync(string licenseNumber, CancellationToken ct = default, Guid? excludeDoctorId = null);
    Task AddAsync(DoctorProfile doctor, CancellationToken ct = default);
    void Update(DoctorProfile doctor);
    void Remove(DoctorProfile doctor);
}