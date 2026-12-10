using MediatR;

namespace Appointment.Api.Features.RescheduleAppointment;

/// <summary>
/// Request to move an appointment to a new time.
/// </summary>
public sealed record RescheduleAppointmentCommand(
    Guid AppointmentId, DateTime NewScheduledAtUtc, Guid ActorId) : IRequest;