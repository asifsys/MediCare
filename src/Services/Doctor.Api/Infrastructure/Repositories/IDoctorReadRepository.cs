using Doctor.Api.Features.Shared;

namespace Doctor.Api.Infrastructure.Repositories;

/// <summary>
/// Contract for read-only doctor queries, kept apart from the write repository.
/// </summary>
public interface IDoctorReadRepository
{
    Task<PagedResult<DoctorListItemDto>> SearchAsync(
        string? query,
        Guid? specialtyId,
        Dictionary<string, string>? columnFilters,
        string? sortBy,
        string sortDir,
        int page,
        int size,
        CancellationToken ct = default);

    Task<DoctorDetailDto?> GetDetailAsync(Guid id, CancellationToken ct = default);
}