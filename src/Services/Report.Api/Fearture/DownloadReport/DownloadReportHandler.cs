using MediatR;
using MediCare.Common.Exceptions;
using Report.Api.Infrastructure.Repositories;
using Report.Api.Infrastructure.Storage;

namespace Report.Api.Features.DownloadReport;

/// <summary>
/// Decides who may open a report file (the patient it belongs to, the authoring doctor, an admin or someone
/// it was shared with) and streams it from storage.
/// </summary>
public sealed class DownloadReportHandler
    : IRequestHandler<DownloadReportQuery, DownloadReportResult>
{
    private readonly IReportRepository _repo;
    private readonly IFileStorage _storage;

    public DownloadReportHandler(IReportRepository repo, IFileStorage storage)
    {
        (_repo, _storage) = (repo, storage);
    }

    public async Task<DownloadReportResult> Handle(
        DownloadReportQuery q, CancellationToken ct)
    {
        var report = await _repo.GetByIdAsync(q.ReportId, ct)
            ?? throw new NotFoundException("Report", q.ReportId);

        // Authorization
        // Who may open the file: the patient it belongs to, the doctor who wrote it, an admin, or a user it
        // was explicitly shared with. NOTE: the report's confidential flag is stored but not used in this
        // decision.
        var isOwner = report.PatientId == q.RequestingUserId;
        var isAuthorDoctor = report.DoctorId == q.RequestingUserId;
        var isAdmin = q.RequestingRole == "Admin";
        var isShared = report.IsSharedWith(q.RequestingUserId);

        // Deny by default: access is granted only when one of the four conditions holds.
        if (!isOwner && !isAuthorDoctor && !isAdmin && !isShared)
            throw new ForbiddenException("You do not have access to this report.");

        var stream = await _storage.OpenReadAsync(report.BlobUrl, ct);

        return new DownloadReportResult(
            stream, report.FileName, report.MimeType, report.SizeBytes);
    }
}