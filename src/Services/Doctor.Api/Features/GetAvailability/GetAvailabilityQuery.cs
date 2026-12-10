using MediatR;
using Doctor.Api.Features.Shared;

namespace Doctor.Api.Features.GetAvailability;

/// <summary>
/// Query for a doctor's availability windows.
/// </summary>
public sealed record GetAvailabilityQuery(Guid DoctorId) : IRequest<IReadOnlyList<AvailabilitySlotDto>>;