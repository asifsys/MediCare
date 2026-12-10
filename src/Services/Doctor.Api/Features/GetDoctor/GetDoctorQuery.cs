using MediatR;
using Doctor.Api.Features.Shared;

namespace Doctor.Api.Features.GetDoctor;

/// <summary>
/// Query for a single doctor profile.
/// </summary>
public sealed record GetDoctorQuery(Guid Id) : IRequest<DoctorDetailDto>;