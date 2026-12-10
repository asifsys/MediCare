using System.ComponentModel.DataAnnotations;

namespace MediCare.Web.Models.Account;

/// <summary>
/// Fields and validation messages of the sign-in form. The password length check only filters empty or
/// garbage input; the real check is done by the Identity service.
/// </summary>
public class LoginViewModel
{
    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [Display(Name = "Email")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Password is required.")]
    [DataType(DataType.Password)]
    [MinLength(6, ErrorMessage = "Password must be at least 6 characters.")]
    public string Password { get; set; } = "";
}