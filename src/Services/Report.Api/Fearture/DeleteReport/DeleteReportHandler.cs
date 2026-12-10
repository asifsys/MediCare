using MediatR;
using MediCare.Common.Exceptions;
using MediCare.Common.Time;
using Report.Api.Infrastructure.Repositories;
using Report.Api.Infrastructure.Storage;

namespace Report.Api.Features.DeleteReport;

/// <summary>
/// Deletes a report if the caller is the authoring doctor or an admin: removes the stored file first, then
/// the database record.
/// </summary>
public sealed class DeleteReportHandler : IRequestHandler<DeleteReportCommand>
{
    private readonly IReportRepository _repo;
    private readonly IFileStorage _storage;
    private readonly IUnitOfWork _uow;

    public DeleteReportHandler(
        IReportRepository repo, IFileStorage storage, IUnitOfWork uow)
    {
        (_repo, _storage, _uow) = (repo, storage, uow);
    }

    public async Task Handle(DeleteReportCommand cmd, CancellationToken ct)
    {
        var report = await _repo.GetByIdAsync(cmd.ReportId, ct)
            ?? throw new NotFoundException("Report", cmd.ReportId);

        // Only the doctor who wrote the report, or an admin, may delete it.
        var isAuthor = report.DoctorId == cmd.RequestingUserId;
        var isAdmin = cmd.RequestingRole == "Admin";

        if (!isAuthor && !isAdmin)
            throw new ForbiddenException("Only the authoring doctor or an admin can delete this report.");

        // Remove the file first, then the DB record
        // The file is deleted before the record. If the database save then fails, the record remains but its
        // file is gone.
        await _storage.DeleteAsync(report.BlobUrl, ct);
        _repo.Remove(report);
        await _uow.SaveChangesAsync(ct);
    }
}