using FluentValidation;

namespace Doctor.Api.Features.AddAvailability;

/// <summary>
/// Early checks: a doctor is given, the slot length is 5 to 120 minutes and the window ends after it starts.
/// </summary>
public sealed class AddAvailabilityValidator : AbstractValidator<AddAvailabilityCommand>
{
    public AddAvailabilityValidator()
    {
        RuleFor(x => x.DoctorId).NotEmpty();
        RuleFor(x => x.SlotMinutes).InclusiveBetween(5, 120);
        RuleFor(x => x.EndTime).GreaterThan(x => x.StartTime)
            .WithMessage("End time must be after start time.");
    }
}