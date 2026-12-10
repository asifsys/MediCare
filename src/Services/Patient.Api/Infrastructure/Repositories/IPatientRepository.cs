using Patient.Api.Domain;

namespace Patient.Api.Infrastructure.Repositories;

/// <summary>
/// Contract for loading and saving patient aggregates. Handlers depend on it rather than on EF Core, which
/// keeps them testable.
/// </summary>
public interface IPatientRepository
{
    Task<PatientProfile?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<PatientProfile?> GetByUserIdAsync(Guid userId, CancellationToken ct = default);
    Task AddAsync(PatientProfile patient, CancellationToken ct = default);
    void Update(PatientProfile patient);
}