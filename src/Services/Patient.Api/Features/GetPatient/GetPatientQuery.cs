using MediatR;
using Patient.Api.Features.Shared;

namespace Patient.Api.Features.GetPatient;

/// <summary>
/// Query for a single patient by id.
/// </summary>
public sealed record GetPatientQuery(Guid Id) : IRequest<PatientDetailDto>;