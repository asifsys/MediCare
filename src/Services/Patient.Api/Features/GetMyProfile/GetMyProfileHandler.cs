using MediatR;
using MediCare.Common.Exceptions;
using Patient.Api.Features.Shared;
using Patient.Api.Infrastructure.Repositories;

namespace Patient.Api.Features.GetMyProfile;

/// <summary>
/// Lets a signed-in patient fetch their own profile using only their login identity, so no patient id has to
/// be supplied or guessed.
/// </summary>
public sealed class GetMyProfileHandler : IRequestHandler<GetMyProfileQuery, PatientDetailDto>
{
    private readonly IPatientReadRepository _read;

    public GetMyProfileHandler(IPatientReadRepository read)
    {
        _read = read;
    }

    public async Task<PatientDetailDto> Handle(GetMyProfileQuery q, CancellationToken ct)
    {
        return await _read.GetDetailByUserIdAsync(q.UserId, ct)
            ?? throw new NotFoundException("Patient profile", q.UserId);
    }
}