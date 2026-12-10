using MediatR;
using MediCare.Common.Time;
using Report.Api.Domain;
using Report.Api.Infrastructure.Repositories;
using Report.Api.Infrastructure.Storage;

namespace Report.Api.Features.UploadReport;

/// <summary>
/// Stores the file, then creates the report record that points to it.
/// </summary>
public sealed class UploadReportHandler : IRequestHandler<UploadReportCommand, Guid>
{
    private readonly IReportRepository _repo;
    private readonly IFileStorage _storage;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;

    public UploadReportHandler(
        IReportRepository repo, IFileStorage storage, IUnitOfWork uow, IClock clock)
    {
        (_repo, _storage, _uow, _clock) = (repo, storage, uow, clock);
    }

    public async Task<Guid> Handle(UploadReportCommand cmd, CancellationToken ct)
    {
        // 1. Save the file first — if this fails, no DB record is created
        // Order matters: with the file saved first, a storage failure leaves no database record pointing to a
        // missing file.
        var blobUrl = await _storage.SaveAsync(
            cmd.FileStream, cmd.FileName, cmd.MimeType, ct);

        // 2. Create the aggregate
        var report = ReportRecord.Create(
            cmd.PatientId,
            cmd.DoctorId,
            cmd.AppointmentId,
            cmd.Type,
            cmd.Title,
            cmd.Summary,
            blobUrl,
            cmd.FileName,
            cmd.MimeType,
            cmd.SizeBytes,
            cmd.IsConfidential,
            _clock);

        await _repo.AddAsync(report, ct);
        // If this save fails, the stored file is left behind as an orphan; that is the safer failure than a
        // record without a file.
        await _uow.SaveChangesAsync(ct);

        return report.Id;
    }
}