using MediatR;

namespace Report.Api.Features.ShareReport;

/// <summary>
/// Request for a patient to give another user access to one of their reports.
/// </summary>
public sealed record ShareReportCommand(
    Guid ReportId,
    Guid OwnerId,
    Guid SharedWithUserId,
    DateTime? ExpiresAtUtc) : IRequest<Guid>;