using MediatR;
using MediCare.Common.Exceptions;
using MediCare.Common.Time;
using Appointment.Api.Infrastructure.Repositories;

namespace Appointment.Api.Features.ConfirmAppointment;

/// <summary>
/// Loads the appointment, lets the domain confirm it (only allowed from Pending) and saves.
/// </summary>
public sealed class ConfirmAppointmentHandler : IRequestHandler<ConfirmAppointmentCommand>
{
    private readonly IAppointmentRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;

    public ConfirmAppointmentHandler(
        IAppointmentRepository repo, IUnitOfWork uow, IClock clock)
    {
        (_repo, _uow, _clock) = (repo, uow, clock);
    }

    public async Task Handle(ConfirmAppointmentCommand cmd, CancellationToken ct)
    {
        var appt = await _repo.GetByIdAsync(cmd.AppointmentId, ct)
            ?? throw new NotFoundException("Appointment", cmd.AppointmentId);

        // The domain rule allows confirming only from Pending.
        appt.Confirm(cmd.ActorId, _clock);
        _repo.Update(appt);
        await _uow.SaveChangesAsync(ct);
    }
}