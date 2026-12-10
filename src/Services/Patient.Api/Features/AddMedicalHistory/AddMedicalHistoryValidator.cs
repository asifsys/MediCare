using FluentValidation;

namespace Patient.Api.Features.AddMedicalHistory;

/// <summary>
/// Early input checks: condition present and bounded, notes limited in length.
/// </summary>
public sealed class AddMedicalHistoryValidator : AbstractValidator<AddMedicalHistoryCommand>
{
    public AddMedicalHistoryValidator()
    {
        RuleFor(x => x.PatientId).NotEmpty();
        RuleFor(x => x.Condition).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Notes).MaximumLength(2000);
    }
}