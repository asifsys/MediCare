using MediatR;

namespace Appointment.Api.Features.CancelAppointment;

/// <summary>
/// Request to cancel an appointment, recording who did it and why.
/// </summary>
public sealed record CancelAppointmentCommand(
    Guid AppointmentId, Guid ActorId, string Reason) : IRequest;