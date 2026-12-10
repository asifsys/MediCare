using MediatR;
using MediCare.Common.Exceptions;
using MediCare.Common.Time;
using Patient.Api.Domain;
using Patient.Api.Infrastructure.Repositories;

namespace Patient.Api.Features.CreatePatient;

/// <summary>
/// Creates a patient profile, making sure the account does not already have one, and applies the optional
/// phone number and blood group.
/// </summary>
public sealed class CreatePatientHandler : IRequestHandler<CreatePatientCommand, Guid>
{
    private readonly IPatientRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;

    public CreatePatientHandler(IPatientRepository repo, IUnitOfWork uow, IClock clock)
    {
        (_repo, _uow, _clock) = (repo, uow, clock);
    }

    public async Task<Guid> Handle(CreatePatientCommand cmd, CancellationToken ct)
    {
        // One medical profile per user account.
        var existing = await _repo.GetByUserIdAsync(cmd.UserId, ct);
        if (existing is not null)
            throw new ConflictException("A patient profile already exists for this user.");

        var patient = PatientProfile.Create(
            cmd.UserId, cmd.FirstName, cmd.LastName, cmd.Dob, cmd.Gender, _clock);

        // Optional extras are applied through the aggregate's own methods so the same trimming rules apply as
        // for later updates.
        if (!string.IsNullOrWhiteSpace(cmd.Phone))
        {
            patient.UpdateContact(cmd.Phone, null, null, null, _clock);
        }
        if (!string.IsNullOrWhiteSpace(cmd.BloodGroup))
        {
            patient.SetBloodGroup(cmd.BloodGroup, _clock);
        }

        await _repo.AddAsync(patient, ct);
        await _uow.SaveChangesAsync(ct);

        return patient.Id;
    }
}