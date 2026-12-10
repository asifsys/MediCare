using MediatR;
using MediCare.Common.Exceptions;
using MediCare.Common.Time;
using Patient.Api.Infrastructure.Repositories;

namespace Patient.Api.Features.UpdatePatient;

/// <summary>
/// Loads the patient and applies the new contact and insurance details through the aggregate.
/// </summary>
public sealed class UpdatePatientHandler : IRequestHandler<UpdatePatientCommand>
{
    private readonly IPatientRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;

    public UpdatePatientHandler(IPatientRepository repo, IUnitOfWork uow, IClock clock)
    {
        (_repo, _uow, _clock) = (repo, uow, clock);
    }

    public async Task Handle(UpdatePatientCommand cmd, CancellationToken ct)
    {
        var patient = await _repo.GetByIdAsync(cmd.Id, ct)
            ?? throw new NotFoundException("Patient", cmd.Id);

        // Both calls overwrite the stored values with what was supplied; a null clears the stored value.
        patient.UpdateContact(
            cmd.Phone, cmd.Address,
            cmd.EmergencyContactName, cmd.EmergencyContactPhone, _clock);

        patient.UpdateInsurance(cmd.InsuranceProvider, cmd.InsuranceNumber, _clock);

        _repo.Update(patient);
        await _uow.SaveChangesAsync(ct);
    }
}