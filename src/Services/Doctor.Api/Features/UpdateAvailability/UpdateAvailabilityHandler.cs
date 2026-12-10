using MediatR;
using MediCare.Common.Exceptions;
using MediCare.Common.Time;
using Doctor.Api.Infrastructure.Repositories;

namespace Doctor.Api.Features.UpdateAvailability;

/// <summary>
/// Loads the doctor and deactivates the requested window. When Deactivate is false the handler changes
/// nothing.
/// </summary>
public sealed class UpdateAvailabilityHandler : IRequestHandler<UpdateAvailabilityCommand>
{
    private readonly IDoctorRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;

    public UpdateAvailabilityHandler(IDoctorRepository repo, IUnitOfWork uow, IClock clock)
    {
        (_repo, _uow, _clock) = (repo, uow, clock);
    }

    public async Task Handle(UpdateAvailabilityCommand cmd, CancellationToken ct)
    {
        var doctor = await _repo.GetByIdAsync(cmd.DoctorId, ct)
            ?? throw new NotFoundException("Doctor", cmd.DoctorId);

        // Only deactivation is implemented; there is no re-activation path through this use case.
        if (cmd.Deactivate) doctor.DeactivateAvailability(cmd.SlotId, _clock);

        _repo.Update(doctor);
        await _uow.SaveChangesAsync(ct);
    }
}