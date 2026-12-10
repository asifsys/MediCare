using MediatR;
using Patient.Api.Features.Shared;

namespace Patient.Api.Features.SearchPatients;

/// <summary>
/// Search options for the staff patient list.
/// </summary>
public sealed record SearchPatientsQuery(
    int Page,
    int Size,
    string? SortBy,
    string SortDir,
    string? Q,
    Dictionary<string, string>? Filters) : IRequest<PagedResult<PatientListItemDto>>;