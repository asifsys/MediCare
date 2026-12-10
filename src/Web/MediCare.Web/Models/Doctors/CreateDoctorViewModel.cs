using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MediCare.Web.Models.Doctors;

public sealed class CreateDoctorViewModel : IValidatableObject
{
    [Required, EmailAddress, StringLength(320)]
    public string Email { get; set; } = "";

    [Required, StringLength(200, MinimumLength = 2)]
    public string FirstName { get; set; } = "";

    [Required, StringLength(200, MinimumLength = 2)]
    public string LastName { get; set; } = "";

    [Required, StringLength(50)]
    public string LicenseNumber { get; set; } = "";

    [Range(typeof(decimal), "0", "9999999")]
    public decimal ConsultationFee { get; set; }

    [Range(0, 80)]
    public int YearsExperience { get; set; }

    [Required]
    public Guid? SpecialtyId { get; set; }

    [StringLength(2000)]
    public string? Bio { get; set; }

    [Required, DataType(DataType.Date)]
    public DateTime? AvailableDate { get; set; }

    [Required]
    public TimeOnly? StartTime { get; set; }

    [Required]
    public TimeOnly? EndTime { get; set; }

    [Range(5, 120)]
    public int SlotMinutes { get; set; } = 30;

    [Required, StringLength(100, MinimumLength = 8)]
    [DataType(DataType.Password)]
    public string InitialPassword { get; set; } = "";

    public List<SelectListItem> Specialties { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (StartTime.HasValue && EndTime.HasValue)
        {
            if (EndTime.Value <= StartTime.Value)
                yield return new ValidationResult("End time must be after start time.", [nameof(EndTime)]);
            else if (SlotMinutes > (EndTime.Value - StartTime.Value).TotalMinutes)
                yield return new ValidationResult("Slot duration cannot exceed the availability window.", [nameof(SlotMinutes)]);
        }

        if (AvailableDate.HasValue && AvailableDate.Value.Date < DateTime.Today)
            yield return new ValidationResult("Availability date cannot be in the past.", [nameof(AvailableDate)]);
    }
}
