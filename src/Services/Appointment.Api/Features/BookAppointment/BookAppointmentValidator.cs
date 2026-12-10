using FluentValidation;

namespace Appointment.Api.Features.BookAppointment;

/// <summary>
/// Early, cheap input checks (ids present, future time, sensible duration and fee) so bad requests fail fast
/// with clear messages. The domain re-checks the important ones.
/// </summary>
public sealed class BookAppointmentValidator : AbstractValidator<BookAppointmentCommand>
{
    public BookAppointmentValidator()
    {
        RuleFor(x => x.PatientId).NotEmpty();
        RuleFor(x => x.DoctorId).NotEmpty();
        // The doctor's name is copied onto the appointment so history stays correct if the doctor later
        // changes it. NOTE: it comes from the client request and is not checked against Doctor.Api.
        RuleFor(x => x.PatientFullName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.DoctorNameSnapshot).NotEmpty().MaximumLength(200);
        // Reject past times early with a friendly message; the domain checks again.
        RuleFor(x => x.ScheduledAtUtc).GreaterThan(DateTime.UtcNow);
        RuleFor(x => x.DurationMinutes).InclusiveBetween(5, 240);
        // A fee cannot be negative. NOTE: the fee also comes from the client request and is not verified
        // against the doctor's real fee.
        RuleFor(x => x.ConsultationFee).GreaterThanOrEqualTo(0);
    }
}