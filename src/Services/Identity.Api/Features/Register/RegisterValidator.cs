using FluentValidation;

namespace Identity.Api.Features.Register;

/// <summary>
/// Input rules for sign-up: e-mail format, password of at least 8 characters, a bounded name and one of the
/// known roles.
/// </summary>
public sealed class RegisterValidator : AbstractValidator<RegisterCommand>
{
    public RegisterValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8);
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(200);
        // Only the known roles are accepted. NOTE: the register endpoint is anonymous, so anyone can
        // currently create an Admin account; restrict this role before production.
        RuleFor(x => x.Role).NotEmpty().Must(r => r is "Patient" or "Doctor" or "Admin")
            .WithMessage("Role must be Patient, Doctor, or Admin.");
    }
}