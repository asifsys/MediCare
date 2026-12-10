using FluentValidation;

namespace Patient.Api.Features.CreatePatient;

/// <summary>
/// Input rules for a new profile: names present, birth date in the past, gender from a fixed list and a short
/// blood group.
/// </summary>
public sealed class CreatePatientValidator : AbstractValidator<CreatePatientCommand>
{
    public CreatePatientValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Dob).LessThan(DateOnly.FromDateTime(DateTime.UtcNow))
            .WithMessage("Date of birth must be in the past.");
        // A fixed list of values keeps reporting consistent; 'PreferNotToSay' respects the patient's choice.
        RuleFor(x => x.Gender).NotEmpty().Must(g => g is "Male" or "Female" or "Other" or "PreferNotToSay")
            .WithMessage("Gender must be Male, Female, Other, or PreferNotToSay.");
        RuleFor(x => x.BloodGroup).MaximumLength(5)
            .When(x => !string.IsNullOrWhiteSpace(x.BloodGroup));
    }
}

