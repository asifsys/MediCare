using MediatR;
using MediCare.Common.Exceptions;
using Patient.Api.Features.Shared;
using Patient.Api.Infrastructure.Repositories;

namespace Patient.Api.Features.GetPatient;

/// <summary>
/// Read-only: returns a patient's full record by id, or not-found.
/// </summary>
public sealed class GetPatientHandler : IRequestHandler<GetPatientQuery, PatientDetailDto>
{
    private readonly IPatientReadRepository _read;

    public GetPatientHandler(IPatientReadRepository read)
    {
        _read = read;
    }

    public async Task<PatientDetailDto> Handle(GetPatientQuery q, CancellationToken ct)
    {
        return await _read.GetDetailAsync(q.Id, ct)
            ?? throw new NotFoundException("Patient", q.Id);
    }
}