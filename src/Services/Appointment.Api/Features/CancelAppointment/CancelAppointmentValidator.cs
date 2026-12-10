using FluentValidation;

namespace Appointment.Api.Features.CancelAppointment;

/// <summary>
/// A cancellation must carry a reason of reasonable length, which feeds the audit history.
/// </summary>
public sealed class CancelAppointmentValidator : AbstractValidator<CancelAppointmentCommand>
{
    public CancelAppointmentValidator()
    {
        RuleFor(x => x.AppointmentId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
    }
}