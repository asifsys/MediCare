using MediatR;

namespace Patient.Api.Features.AddAllergy;

/// <summary>
/// Request to record an allergy for a patient.
/// </summary>
public sealed record AddAllergyCommand(
    Guid PatientId,
    string Allergen,
    string Severity,
    string? Reaction) : IRequest<Guid>;