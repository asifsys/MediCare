using MediatR;
using Appointment.Api.Features.Shared;
using Appointment.Api.Infrastructure.Repositories;

namespace Appointment.Api.Features.GetMyAppointments;

/// <summary>
/// Returns the caller's own appointments: patients see theirs, doctors see the ones assigned to them.
/// </summary>
public sealed class GetMyAppointmentsHandler : IRequestHandler<GetMyAppointmentsQuery, PagedResult<AppointmentListItemDto>>
{
    private readonly IAppointmentReadRepository _read;
    public GetMyAppointmentsHandler(IAppointmentReadRepository read)
    {
        _read = read;
    }

    public Task<PagedResult<AppointmentListItemDto>> Handle( GetMyAppointmentsQuery q, CancellationToken ct)
    {
        // Patients are limited to their own appointments and doctors to theirs; for other roles both filters
        // stay empty.
        Guid? patientId = q.Role == "Patient" ? q.UserId : null;
        Guid? doctorId = q.Role == "Doctor" ? q.UserId : null;

        // 13 args, matching the interface exactly.
        return _read.SearchAsync(
            filterPatientId: patientId,
            filterDoctorId: doctorId,
            status: null,
            type: null,
            fromUtc: null,
            toUtc: null,
            query: null,
            columnFilters: null,
            sortBy: "scheduledAtUtc",
            sortDir: "desc",
            page: q.Page,
            size: q.Size,
            ct: ct);
    }
}