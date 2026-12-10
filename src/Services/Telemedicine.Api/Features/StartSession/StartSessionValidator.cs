using FluentValidation;

namespace Telemedicine.Api.Features.StartSession;

/// <summary>
/// Early checks: an appointment, a user and a known role are supplied.
/// </summary>
public sealed class StartSessionValidator : AbstractValidator<StartSessionCommand>
{
    public StartSessionValidator()
    {
        RuleFor(x => x.AppointmentId).NotEmpty();
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Role).NotEmpty()
            .Must(r => r is "Patient" or "Doctor" or "Admin")
            .WithMessage("Role must be Patient, Doctor, or Admin.");
    }
}