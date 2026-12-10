using FluentValidation;

namespace Report.Api.Features.UploadReport;

/// <summary>
/// Early checks: ids present, bounded text lengths, a non-empty file with a name and type.
/// </summary>
public sealed class UploadReportValidator : AbstractValidator<UploadReportCommand>
{
    public UploadReportValidator()
    {
        RuleFor(x => x.PatientId).NotEmpty();
        RuleFor(x => x.DoctorId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Summary).MaximumLength(2000);
        RuleFor(x => x.FileName).NotEmpty().MaximumLength(300);
        RuleFor(x => x.MimeType).NotEmpty().MaximumLength(100);
        RuleFor(x => x.SizeBytes).GreaterThan(0);
        RuleFor(x => x.FileStream).NotNull();
    }
}