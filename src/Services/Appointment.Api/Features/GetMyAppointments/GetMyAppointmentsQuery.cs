using MediatR;
using Appointment.Api.Features.Shared;

namespace Appointment.Api.Features.GetMyAppointments;

/// <summary>
/// Query for the signed-in user's appointments, with paging.
/// </summary>
public sealed record GetMyAppointmentsQuery(Guid UserId, string Role, int Page, int Size) : IRequest<PagedResult<AppointmentListItemDto>>;