using MediatR;

namespace Doctor.Api.Features.UpdateAvailability;

/// <summary>
/// Request to change an availability window. At present only deactivation is supported.
/// </summary>
public sealed record UpdateAvailabilityCommand(
    Guid DoctorId, Guid SlotId, bool Deactivate) : IRequest;