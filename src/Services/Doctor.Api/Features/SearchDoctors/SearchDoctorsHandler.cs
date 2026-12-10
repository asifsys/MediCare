using Doctor.Api.Features.SearchDoctors;
using Doctor.Api.Features.Shared;
using Doctor.Api.Infrastructure.Repositories;
using MediatR;

/// <summary>
/// Read-only doctor search: passes text, specialty, column filters, sorting and paging to the read
/// repository.
/// </summary>
public sealed class SearchDoctorsHandler : IRequestHandler<SearchDoctorsQuery, PagedResult<DoctorListItemDto>>
{
    private readonly IDoctorReadRepository _read;

    public SearchDoctorsHandler(IDoctorReadRepository read)
    {
        _read = read;
    }

    public Task<PagedResult<DoctorListItemDto>> Handle(
        SearchDoctorsQuery q, CancellationToken ct)
    {
        return _read.SearchAsync(q.Q, q.SpecialtyId, q.Filters, q.SortBy, q.SortDir, q.Page, q.Size, ct);
    }
}