using Patient.Api.Features.Shared;

namespace Patient.Api.Infrastructure.Repositories;

/// <summary>
/// Contract for read-only patient queries (search and detail), kept apart from the write repository.
/// </summary>
public interface IPatientReadRepository
{
    Task<PagedResult<PatientListItemDto>> SearchAsync(
        string? query,
        Dictionary<string, string>? columnFilters,
        string? sortBy,
        string sortDir,
        int page,
        int size,
        CancellationToken ct = default);

    Task<PatientDetailDto?> GetDetailAsync(Guid id, CancellationToken ct = default);
    Task<PatientDetailDto?> GetDetailByUserIdAsync(Guid userId, CancellationToken ct = default);
}