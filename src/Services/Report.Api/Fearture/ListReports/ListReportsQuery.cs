using MediatR;
using Report.Api.Features.Shared;

namespace Report.Api.Features.ListReports;

/// <summary>
/// Filter, sort and paging options for listing reports. The controller narrows it to the caller's own data
/// for patients and doctors.
/// </summary>
public sealed record ListReportsQuery(
    Guid? PatientId,
    Guid? DoctorId,
    string? Type,
    DateTime? FromUtc,
    DateTime? ToUtc,
    int Page,
    int Size,
    string? SortBy,
    string SortDir,
    string? Q,
    Dictionary<string, string>? Filters) : IRequest<PagedResult<ReportListItemDto>>;