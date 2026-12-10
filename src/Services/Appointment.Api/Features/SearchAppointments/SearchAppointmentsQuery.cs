using MediatR;
using Appointment.Api.Features.Shared;

namespace Appointment.Api.Features.SearchAppointments;

/// <summary>
/// Filter, sort and paging options for staff searching appointments.
/// </summary>
public sealed record SearchAppointmentsQuery(
    Guid? PatientId, Guid? DoctorId,
    string? Status, string? Type,
    DateTime? FromUtc, DateTime? ToUtc,
    int Page, int Size, string? SortBy, string SortDir,
    string? Q, Dictionary<string, string>? Filters)
    : IRequest<PagedResult<AppointmentListItemDto>>;