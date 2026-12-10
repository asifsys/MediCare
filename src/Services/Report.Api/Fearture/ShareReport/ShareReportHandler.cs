using MediatR;
using MediCare.Common.Exceptions;
using MediCare.Common.Time;
using Report.Api.Infrastructure.Repositories;

namespace Report.Api.Features.ShareReport;

/// <summary>
/// Lets only the patient who owns a report share it, then records the share.
/// </summary>
public sealed class ShareReportHandler : IRequestHandler<ShareReportCommand, Guid>
{
    private readonly IReportRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;

    public ShareReportHandler(IReportRepository repo, IUnitOfWork uow, IClock clock)
    {
        (_repo, _uow, _clock) = (repo, uow, clock);
    }

    public async Task<Guid> Handle(ShareReportCommand cmd, CancellationToken ct)
    {
        var report = await _repo.GetByIdAsync(cmd.ReportId, ct)
            ?? throw new NotFoundException("Report", cmd.ReportId);

        // Only the patient owner can share
        // Only the patient the report belongs to can decide who else sees it, not the doctor and not an
        // admin.
        if (report.PatientId != cmd.OwnerId)
            throw new ForbiddenException("Only the patient who owns the report can share it.");

        var shareId = report.ShareWith(cmd.SharedWithUserId, cmd.ExpiresAtUtc, _clock);
        _repo.Update(report);
        await _uow.SaveChangesAsync(ct);
        return shareId;
    }
}