using MediatR;
using MediCare.Common.Exceptions;
using Report.Api.Features.Shared;
using Report.Api.Infrastructure.Repositories;

namespace Report.Api.Features.GetReport;

/// <summary>
/// Read-only: returns a report's metadata, prescriptions and shares, or not-found. It does not check who is
/// asking.
/// </summary>
public sealed class GetReportHandler : IRequestHandler<GetReportQuery, ReportDetailDto>
{
    private readonly IReportReadRepository _read;
    public GetReportHandler(IReportReadRepository read)
    {
        _read = read;
    }

    public async Task<ReportDetailDto> Handle(GetReportQuery q, CancellationToken ct)
    {
        return await _read.GetDetailAsync(q.Id, ct)
            ?? throw new NotFoundException("Report", q.Id);
    }
}