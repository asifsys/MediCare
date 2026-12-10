using MediatR;
using MediCare.Common.Exceptions;
using MediCare.Common.Time;
using Patient.Api.Domain;
using Patient.Api.Infrastructure.Repositories;

namespace Patient.Api.Features.AddMedicalHistory;

/// <summary>
/// Loads the patient, creates the history entry through the domain, attaches it and saves.
/// </summary>
public sealed class AddMedicalHistoryHandler : IRequestHandler<AddMedicalHistoryCommand, Guid>
{
    private readonly IPatientRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;

    public AddMedicalHistoryHandler(IPatientRepository repo, IUnitOfWork uow, IClock clock)
    {
        (_repo, _uow, _clock) = (repo, uow, clock);
    }

    public async Task<Guid> Handle(AddMedicalHistoryCommand cmd, CancellationToken ct)
    {
        var patient = await _repo.GetByIdAsync(cmd.PatientId, ct)
            ?? throw new NotFoundException("Patient", cmd.PatientId);

        var entry = MedicalHistory.Create(
            patient.Id, cmd.Condition, cmd.DiagnosedOn, cmd.Notes, _clock);

        // The patient was loaded through EF and is already tracked, so there is no explicit Update call
        // before saving.
        patient.AddMedicalHistory(entry);
        await _uow.SaveChangesAsync(ct);

        return entry.Id;
    }
}