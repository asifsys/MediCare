using Telemedicine.Api.Features.Shared;

namespace Telemedicine.Api.Infrastructure.Repositories;

/// <summary>
/// Contract for read-only session queries, kept apart from the write repository.
/// </summary>
public interface ISessionReadRepository
{
    Task<SessionDto?> GetDetailAsync(Guid id, CancellationToken ct = default);
    Task<PagedResult<SessionListItemDto>> ListForUserAsync(
        Guid userId, string role, int page, int size, CancellationToken ct = default);
}