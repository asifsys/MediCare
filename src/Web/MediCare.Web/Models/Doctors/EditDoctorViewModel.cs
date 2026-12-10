using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MediCare.Web.Models.Doctors;

public sealed class EditDoctorViewModel
{
    [Required]
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    [Required, StringLength(100)]
    public string FirstName { get; set; } = "";

    [Required, StringLength(100)]
    public string LastName { get; set; } = "";

    [Required, StringLength(50)]
    public string LicenseNumber { get; set; } = "";

    [Range(typeof(decimal), "0", "9999999")]
    public decimal ConsultationFee { get; set; }

    [Range(0, 80)]
    public int YearsExperience { get; set; }

    [StringLength(2000)]
    public string? Bio { get; set; }

    public bool IsVerified { get; set; }

    [Required]
    public Guid? SpecialtyId { get; set; }

    [Required, DataType(DataType.Date)]
    public DateTime? AvailableDate { get; set; }

    [Required]
    public TimeOnly? StartTime { get; set; }

    [Required]
    public TimeOnly? EndTime { get; set; }

    [Range(5, 120)]
    public int SlotMinutes { get; set; } = 30;

    public List<SelectListItem> Specialties { get; set; } = [];
}
