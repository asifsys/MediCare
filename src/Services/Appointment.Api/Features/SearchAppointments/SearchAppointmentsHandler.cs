using MediatR;
using Appointment.Api.Features.Shared;
using Appointment.Api.Infrastructure.Repositories;

namespace Appointment.Api.Features.SearchAppointments;

/// <summary>
/// Read-only search for staff: passes the filters, sorting and paging straight to the read repository.
/// </summary>
public sealed class SearchAppointmentsHandler : IRequestHandler<SearchAppointmentsQuery, PagedResult<AppointmentListItemDto>>
{
    private readonly IAppointmentReadRepository _read;
    public SearchAppointmentsHandler(IAppointmentReadRepository read)
    {
        _read = read;
    }

    public Task<PagedResult<AppointmentListItemDto>> Handle(
        SearchAppointmentsQuery q, CancellationToken ct)
    {
        return _read.SearchAsync(
            q.PatientId, q.DoctorId, q.Status, q.Type, q.FromUtc, q.ToUtc,
            q.Q, q.Filters, q.SortBy, q.SortDir, q.Page, q.Size, ct);
    }
}