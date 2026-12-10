using MediatR;

namespace Doctor.Api.Features.AddSpecialty;

/// <summary>
/// Request to tag a doctor with a specialty.
/// </summary>
public sealed record AddSpecialtyCommand(Guid DoctorId, Guid SpecialtyId) : IRequest;