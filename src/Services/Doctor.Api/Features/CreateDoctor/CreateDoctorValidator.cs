using FluentValidation;

namespace Doctor.Api.Features.CreateDoctor;

/// <summary>
/// Input rules for a new doctor profile: names and licence present and bounded, fee not negative, realistic
/// years of experience.
/// </summary>
public sealed class CreateDoctorValidator : AbstractValidator<CreateDoctorCommand>
{
    public CreateDoctorValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LicenseNumber).NotEmpty().MaximumLength(50);
        RuleFor(x => x.ConsultationFee).GreaterThanOrEqualTo(0);
        RuleFor(x => x.YearsExperience).GreaterThanOrEqualTo(0).LessThanOrEqualTo(80);
    }
}