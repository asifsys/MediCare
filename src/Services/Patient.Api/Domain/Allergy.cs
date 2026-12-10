using MediCare.Common.Exceptions;
using MediCare.Common.Time;
using MediCare.SharedKernel;

namespace Patient.Api.Domain;

/// <summary>
/// A known allergy of a patient. Clinicians rely on this to avoid harmful prescriptions, so the severity is
/// limited to a fixed scale (Mild, Moderate, Severe) and the allergen is mandatory.
/// </summary>
public class Allergy : Entity
{
    public Guid PatientId { get; private set; }
    public string Allergen { get; private set; } = default!;
    public string Severity { get; private set; } = default!;   // Mild | Moderate | Severe
    public string? Reaction { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private Allergy() { }

    public static Allergy Create(
        Guid patientId,
        string allergen,
        string severity,
        string? reaction,
        IClock clock)
    {
        if (string.IsNullOrWhiteSpace(allergen))
            throw new DomainException("Allergen is required.");
        // A fixed severity scale keeps the data consistent so clinicians can rely on it.
        if (severity is not ("Mild" or "Moderate" or "Severe"))
            throw new DomainException("Severity must be Mild, Moderate, or Severe.");

        return new Allergy
        {
            PatientId = patientId,
            Allergen = allergen.Trim(),
            Severity = severity,
            Reaction = reaction?.Trim(),
            CreatedAt = clock.UtcNow
        };
    }
}