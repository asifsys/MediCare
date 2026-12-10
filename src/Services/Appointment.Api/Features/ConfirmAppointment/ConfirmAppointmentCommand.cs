using MediatR;

namespace Appointment.Api.Features.ConfirmAppointment;

/// <summary>
/// Request to confirm a pending appointment, from a doctor/admin or automatically after payment.
/// </summary>
public sealed record ConfirmAppointmentCommand(
    Guid AppointmentId, Guid ActorId, string? Note) : IRequest;