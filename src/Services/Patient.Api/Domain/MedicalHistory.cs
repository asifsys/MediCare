using MediCare.Common.Exceptions;
using MediCare.Common.Time;
using MediCare.SharedKernel;

namespace Patient.Api.Domain;

/// <summary>
/// One entry of a patient's medical history: a past or ongoing condition with an optional diagnosis date and
/// notes.
/// </summary>
public class MedicalHistory : Entity
{
    public Guid PatientId { get; private set; }
    public string Condition { get; private set; } = default!;
    public DateOnly? DiagnosedOn { get; private set; }
    public string? Notes { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private MedicalHistory() { }

    public static MedicalHistory Create(
        Guid patientId,
        string condition,
        DateOnly? diagnosedOn,
        string? notes,
        IClock clock)
    {
        if (string.IsNullOrWhiteSpace(condition))
            throw new DomainException("Condition is required.");

        return new MedicalHistory
        {
            PatientId = patientId,
            Condition = condition.Trim(),
            DiagnosedOn = diagnosedOn,
            Notes = notes?.Trim(),
            CreatedAt = clock.UtcNow
        };
    }
}