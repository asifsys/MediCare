using MediatR;

namespace Report.Api.Features.DownloadReport;

/// <summary>
/// Request to download a report file, carrying who is asking.
/// </summary>
public sealed record DownloadReportQuery(Guid ReportId, Guid RequestingUserId, string RequestingRole)
    : IRequest<DownloadReportResult>;

/// <summary>
/// The file stream and the details needed to send it to the browser.
/// </summary>
public sealed record DownloadReportResult(
    Stream Content, string FileName, string MimeType, long SizeBytes);