using MediatR;

namespace Report.Api.Features.DeleteReport;

/// <summary>
/// Request to delete a report, carrying who is asking so the handler can check permission.
/// </summary>
public sealed record DeleteReportCommand(Guid ReportId, Guid RequestingUserId, string RequestingRole): IRequest;