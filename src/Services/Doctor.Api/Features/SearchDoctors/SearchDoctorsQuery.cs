using MediatR;
using Doctor.Api.Features.Shared;

namespace Doctor.Api.Features.SearchDoctors;

/// <summary>
/// Search options for the public doctor directory.
/// </summary>
public sealed record SearchDoctorsQuery(int Page, int Size, string? SortBy, string SortDir,string? Q, Guid? SpecialtyId,
    Dictionary<string, string>? Filters) : IRequest<PagedResult<DoctorListItemDto>>;