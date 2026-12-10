using MediatR;
using MediCare.Common.Exceptions;
using MediCare.Common.Time;
using Appointment.Api.Infrastructure.Repositories;

namespace Appointment.Api.Features.CancelAppointment;

/// <summary>
/// Loads the appointment, lets the domain decide whether cancelling is allowed, and saves.
/// </summary>
public sealed class CancelAppointmentHandler : IRequestHandler<CancelAppointmentCommand>
{
    private readonly IAppointmentRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;

    public CancelAppointmentHandler(IAppointmentRepository repo, IUnitOfWork uow, IClock clock)
    {
        (_repo, _uow, _clock) = (repo, uow, clock);
    }

    public async Task Handle(CancelAppointmentCommand cmd, CancellationToken ct)
    {
        // Load the aggregate; an unknown id becomes a not-found error.
        var appt = await _repo.GetByIdAsync(cmd.AppointmentId, ct)
            ?? throw new NotFoundException("Appointment", cmd.AppointmentId);

        // The domain object decides whether cancelling is allowed. NOTE: this handler does not check that the
        // caller owns the appointment, so any signed-in user who knows an id can cancel it.
        appt.Cancel(cmd.ActorId, cmd.Reason, _clock);
        _repo.Update(appt);
        // One save stores the new status, the history entry and the outbox message together.
        await _uow.SaveChangesAsync(ct);
    }
}