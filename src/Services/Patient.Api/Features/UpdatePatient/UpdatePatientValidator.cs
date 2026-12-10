using FluentValidation;

namespace Patient.Api.Features.UpdatePatient;

/// <summary>
/// Input rules for updating a patient: the id is required and each contact, emergency-contact and insurance
/// field has a maximum length that matches the database column, so over-long text is rejected with a clear
/// message instead of a database error.
/// </summary>
public sealed class UpdatePatientValidator : AbstractValidator<UpdatePatientCommand>
{
    public UpdatePatientValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Phone).MaximumLength(30);
        RuleFor(x => x.Address).MaximumLength(500);
        RuleFor(x => x.EmergencyContactName).MaximumLength(200);
        RuleFor(x => x.EmergencyContactPhone).MaximumLength(30);
        RuleFor(x => x.InsuranceProvider).MaximumLength(200);
        RuleFor(x => x.InsuranceNumber).MaximumLength(100);
    }
}