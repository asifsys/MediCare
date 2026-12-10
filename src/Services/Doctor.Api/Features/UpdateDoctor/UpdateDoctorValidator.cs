using FluentValidation;

namespace Doctor.Api.Features.UpdateDoctor;

public sealed class UpdateDoctorValidator : AbstractValidator<UpdateDoctorCommand>
{
    public UpdateDoctorValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Bio).MaximumLength(2000);
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100).When(x => x.FirstName is not null);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100).When(x => x.LastName is not null);
        RuleFor(x => x.LicenseNumber).NotEmpty().MaximumLength(50).When(x => x.LicenseNumber is not null);
        RuleFor(x => x.YearsExperience).InclusiveBetween(0, 80).When(x => x.YearsExperience.HasValue);
        RuleFor(x => x.ConsultationFee).GreaterThanOrEqualTo(0).When(x => x.ConsultationFee.HasValue);
    }
}
