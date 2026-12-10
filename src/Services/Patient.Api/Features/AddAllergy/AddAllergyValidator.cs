using FluentValidation;

namespace Patient.Api.Features.AddAllergy;

/// <summary>
/// Early input checks: allergen present and bounded, severity from the fixed scale, reaction text limited in
/// length.
/// </summary>
public sealed class AddAllergyValidator : AbstractValidator<AddAllergyCommand>
{
    public AddAllergyValidator()
    {
        RuleFor(x => x.PatientId).NotEmpty();
        RuleFor(x => x.Allergen).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Severity).NotEmpty()
            .Must(s => s is "Mild" or "Moderate" or "Severe");
        RuleFor(x => x.Reaction).MaximumLength(500);
    }
}