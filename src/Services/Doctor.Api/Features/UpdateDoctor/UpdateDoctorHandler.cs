using MediatR;
using MediCare.Common.Exceptions;
using MediCare.Common.Time;
using Doctor.Api.Infrastructure.Repositories;

namespace Doctor.Api.Features.UpdateDoctor;

/// <summary>
/// Applies each provided change (bio, fee, verification) through the aggregate and saves once.
/// </summary>
public sealed class UpdateDoctorHandler : IRequestHandler<UpdateDoctorCommand>
{
    private readonly IDoctorRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;

    public UpdateDoctorHandler(IDoctorRepository repo, IUnitOfWork uow, IClock clock)
    {
        (_repo, _uow, _clock) = (repo, uow, clock);
    }

    public async Task Handle(UpdateDoctorCommand cmd, CancellationToken ct)
    {
        var doctor = await _repo.GetByIdAsync(cmd.Id, ct)
            ?? throw new NotFoundException("Doctor", cmd.Id);

        // Partial update: only fields that were supplied are touched.
        if (cmd.FirstName is not null || cmd.LastName is not null ||
            cmd.LicenseNumber is not null || cmd.YearsExperience.HasValue)
        {
            var firstName = (cmd.FirstName ?? doctor.FirstName).Trim();
            var lastName = (cmd.LastName ?? doctor.LastName).Trim();
            var licenseNumber = (cmd.LicenseNumber ?? doctor.LicenseNumber).Trim();
            var yearsExperience = cmd.YearsExperience ?? doctor.YearsExperience;

            if (!string.Equals(licenseNumber, doctor.LicenseNumber, StringComparison.OrdinalIgnoreCase) &&
                await _repo.LicenseExistsAsync(licenseNumber, ct, doctor.Id))
                throw new MediCare.Common.Exceptions.ConflictException(
                    "This license number is already registered.");

            doctor.UpdateProfessionalDetails(
                firstName, lastName, licenseNumber, yearsExperience, _clock);
        }

        if (cmd.Bio is not null) doctor.UpdateBio(cmd.Bio, _clock);
        if (cmd.ConsultationFee.HasValue) doctor.UpdateFee(cmd.ConsultationFee.Value, _clock);
        // Verification can only be switched on here, never off.
        if (cmd.Verify == true && !doctor.IsVerified) doctor.Verify(_clock);

        _repo.Update(doctor);
        await _uow.SaveChangesAsync(ct);
    }
}