using Payment.Api.Features.Shared;

namespace Payment.Api.Infrastructure.Repositories;

/// <summary>
/// Contract for read-only invoice queries, kept apart from the write repository.
/// </summary>
public interface IInvoiceReadRepository
{
    Task<PagedResult<InvoiceListItemDto>> SearchAsync(
        Guid? patientId, string? status, DateTime? fromUtc, DateTime? toUtc,
        string? query, Dictionary<string, string>? filters,
        string? sortBy, string sortDir, int page, int size, CancellationToken ct = default);

    Task<InvoiceDetailDto?> GetDetailAsync(Guid id, CancellationToken ct = default);
}