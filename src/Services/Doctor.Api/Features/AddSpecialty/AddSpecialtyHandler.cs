using MediatR;
using MediCare.Common.Exceptions;
using MediCare.Common.Time;
using Doctor.Api.Infrastructure.Repositories;

namespace Doctor.Api.Features.AddSpecialty;

/// <summary>
/// Loads the doctor, adds the specialty (ignored if already present) and saves.
/// </summary>
public sealed class AddSpecialtyHandler : IRequestHandler<AddSpecialtyCommand>
{
    private readonly IDoctorRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;

    public AddSpecialtyHandler(IDoctorRepository repo, IUnitOfWork uow, IClock clock)
    {
        (_repo, _uow, _clock) = (repo, uow, clock);
    }

    public async Task Handle(AddSpecialtyCommand cmd, CancellationToken ct)
    {
        var doctor = await _repo.GetByIdAsync(cmd.DoctorId, ct)
            ?? throw new NotFoundException("Doctor", cmd.DoctorId);

        doctor.AddSpecialty(cmd.SpecialtyId, _clock);
        _repo.Update(doctor);
        await _uow.SaveChangesAsync(ct);
    }
}