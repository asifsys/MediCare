using MediatR;
using MediCare.Common.Exceptions;
using MediCare.Common.Time;
using Patient.Api.Domain;
using Patient.Api.Infrastructure.Repositories;

namespace Patient.Api.Features.AddAllergy;

/// <summary>
/// Loads the patient, creates the allergy through the domain (which validates it), attaches it to the patient
/// and saves.
/// </summary>
public sealed class AddAllergyHandler : IRequestHandler<AddAllergyCommand, Guid>
{
    private readonly IPatientRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;

    public AddAllergyHandler(IPatientRepository repo, IUnitOfWork uow, IClock clock)
    {
        (_repo, _uow, _clock) = (repo, uow, clock);
    }

    public async Task<Guid> Handle(AddAllergyCommand cmd, CancellationToken ct)
    {
        var patient = await _repo.GetByIdAsync(cmd.PatientId, ct)
            ?? throw new NotFoundException("Patient", cmd.PatientId);

        var allergy = Allergy.Create(
            patient.Id, cmd.Allergen, cmd.Severity, cmd.Reaction, _clock);

        // The patient was loaded through EF and is already tracked, so there is no explicit Update call
        // before saving.
        patient.AddAllergy(allergy);
        await _uow.SaveChangesAsync(ct);

        return allergy.Id;
    }
}