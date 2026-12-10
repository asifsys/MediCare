using MediatR;

namespace Doctor.Api.Features.AddAvailability;

/// <summary>
/// Request to add a weekly availability window to a doctor.
/// </summary>
public sealed record AddAvailabilityCommand(
    Guid DoctorId, DayOfWeek DayOfWeek,
    TimeOnly StartTime, TimeOnly EndTime, int SlotMinutes) : IRequest<Guid>;