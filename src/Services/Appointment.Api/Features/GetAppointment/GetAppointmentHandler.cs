using MediatR;
using MediCare.Common.Exceptions;
using Appointment.Api.Features.Shared;
using Appointment.Api.Infrastructure.Repositories;

namespace Appointment.Api.Features.GetAppointment;

/// <summary>
/// Read-only use case: returns one appointment with its history, or a not-found error. It uses the read
/// repository so no aggregate has to be loaded.
/// </summary>
public sealed class GetAppointmentHandler : IRequestHandler<GetAppointmentQuery, AppointmentDetailDto>
{
    private readonly IAppointmentReadRepository _read;
    public GetAppointmentHandler(IAppointmentReadRepository read)
    {
        _read = read;
    }

    public async Task<AppointmentDetailDto> Handle(GetAppointmentQuery q, CancellationToken ct)
    {
        return await _read.GetDetailAsync(q.Id, ct)
            ?? throw new NotFoundException("Appointment", q.Id);
    }
}