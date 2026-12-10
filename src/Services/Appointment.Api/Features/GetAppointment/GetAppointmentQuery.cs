using MediatR;
using Appointment.Api.Features.Shared;

namespace Appointment.Api.Features.GetAppointment;

/// <summary>
/// Query for a single appointment by id.
/// </summary>
public sealed record GetAppointmentQuery(Guid Id) : IRequest<AppointmentDetailDto>;