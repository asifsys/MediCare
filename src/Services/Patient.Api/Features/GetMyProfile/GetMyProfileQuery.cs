using MediatR;
using Patient.Api.Features.Shared;

namespace Patient.Api.Features.GetMyProfile;

/// <summary>
/// Query for the profile that belongs to a user account.
/// </summary>
public sealed record GetMyProfileQuery(Guid UserId) : IRequest<PatientDetailDto>;