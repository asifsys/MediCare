using MediatR;
using Report.Api.Features.Shared;
using Report.Api.Infrastructure.Repositories;

namespace Report.Api.Features.ListReports;

/// <summary>
/// Read-only report list with filters, sorting and paging.
/// </summary>
public sealed class ListReportsHandler : IRequestHandler<ListReportsQuery, PagedResult<ReportListItemDto>>
{
    private readonly IReportReadRepository _read;
    public ListReportsHandler(IReportReadRepository read)
    {
        _read = read;
    }

    public Task<PagedResult<ReportListItemDto>> Handle(ListReportsQuery q, CancellationToken ct)
    {
        return _read.SearchAsync(
            q.PatientId, q.DoctorId, q.Type,
            q.FromUtc, q.ToUtc, q.Q, q.Filters,
            q.SortBy, q.SortDir, q.Page, q.Size, ct);
    }
}