using MediatR;
using MediCare.Common.Exceptions;
using MediCare.Common.Time;
using Doctor.Api.Infrastructure.Repositories;

namespace Doctor.Api.Features.AddAvailability;

/// <summary>
/// Loads the doctor, lets the aggregate add the window (it rejects overlaps) and saves.
/// </summary>
public sealed class AddAvailabilityHandler : IRequestHandler<AddAvailabilityCommand, Guid>
{
    private readonly IDoctorRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;

    public AddAvailabilityHandler(IDoctorRepository repo, IUnitOfWork uow, IClock clock)
    {
        (_repo, _uow, _clock) = (repo, uow, clock);
    }

    public async Task<Guid> Handle(AddAvailabilityCommand cmd, CancellationToken ct)
    {
        var doctor = await _repo.GetByIdAsync(cmd.DoctorId, ct)
            ?? throw new NotFoundException("Doctor", cmd.DoctorId);

        var id = doctor.AddAvailability(
            cmd.DayOfWeek, cmd.StartTime, cmd.EndTime, cmd.SlotMinutes, _clock);

        _repo.Update(doctor);
        await _uow.SaveChangesAsync(ct);
        return id;
    }
}