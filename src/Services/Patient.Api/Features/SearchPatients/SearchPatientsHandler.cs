using MediatR;
using Patient.Api.Features.Shared;
using Patient.Api.Infrastructure.Repositories;

namespace Patient.Api.Features.SearchPatients;

/// <summary>
/// Read-only patient search for staff: passes text, filters, sorting and paging to the read repository.
/// </summary>
public sealed class SearchPatientsHandler : IRequestHandler<SearchPatientsQuery, PagedResult<PatientListItemDto>>
{
    private readonly IPatientReadRepository _read;

    public SearchPatientsHandler(IPatientReadRepository read)
    {
        _read = read;
    }

    public Task<PagedResult<PatientListItemDto>> Handle(
        SearchPatientsQuery q, CancellationToken ct)
    {
        return _read.SearchAsync(q.Q, q.Filters, q.SortBy, q.SortDir, q.Page, q.Size, ct);
    }
}