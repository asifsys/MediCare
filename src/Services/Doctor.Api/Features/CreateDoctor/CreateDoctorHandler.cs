
using MediatR;
using MediCare.Common.Exceptions;
using MediCare.Common.Time;
using Doctor.Api.Domain;
using Doctor.Api.Infrastructure.Repositories;

namespace Doctor.Api.Features.CreateDoctor;

/// <summary>
/// Creates a doctor profile after making sure the user has none yet and the licence number is not already
/// registered.
/// </summary>
public sealed class CreateDoctorHandler : IRequestHandler<CreateDoctorCommand, Guid>
{
    private readonly IDoctorRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;

    public CreateDoctorHandler(IDoctorRepository repo, IUnitOfWork uow, IClock clock)
    {
        (_repo, _uow, _clock) = (repo, uow, clock);
    }

    public async Task<Guid> Handle(CreateDoctorCommand cmd, CancellationToken ct)
    {
        // One doctor profile per user account.
        if (await _repo.GetByUserIdAsync(cmd.UserId, ct) is not null)
            throw new ConflictException("A doctor profile already exists for this user.");

        // Normalize before checking uniqueness so whitespace cannot bypass the duplicate check.
        var licenseNumber = cmd.LicenseNumber.Trim();
        if (await _repo.LicenseExistsAsync(licenseNumber, ct))
            throw new ConflictException("This license number is already registered.");

        var doctor = DoctorProfile.Create(
            cmd.UserId, cmd.FirstName, cmd.LastName,
            licenseNumber, cmd.ConsultationFee, cmd.YearsExperience, _clock);

        await _repo.AddAsync(doctor, ct);
        await _uow.SaveChangesAsync(ct);
        return doctor.Id;
    }
}
