using System.ComponentModel.DataAnnotations;

namespace MediCare.Web.Models.Account;

/// <summary>
/// Fields and validation messages of the sign-up form. Its rules (for example an 8-character password) mirror
/// what the Identity service enforces, so users see problems before the request is sent.
/// </summary>
public class RegisterViewModel
{
    [Required, MaxLength(100)]
    [Display(Name = "First Name")]
    public string FirstName { get; set; } = "";

    [Required, MaxLength(100)]
    [Display(Name = "Last Name")]
    public string LastName { get; set; } = "";

    [Required, EmailAddress, MaxLength(200)]
    public string Email { get; set; } = "";

    [Required, DataType(DataType.Password), MinLength(8, ErrorMessage = "Password must be at least 8 characters.")]
    public string Password { get; set; } = "";

    [Required]
    public string Role { get; set; } = "Patient";
}