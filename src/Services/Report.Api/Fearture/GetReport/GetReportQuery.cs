using MediatR;
using Report.Api.Features.Shared;

namespace Report.Api.Features.GetReport;

/// <summary>
/// Query for a report's details.
/// </summary>
public sealed record GetReportQuery(Guid Id) : IRequest<ReportDetailDto>;