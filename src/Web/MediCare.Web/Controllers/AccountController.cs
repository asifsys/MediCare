using MediCare.Web.Models.Account;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

/// <summary>
/// Serves the sign-in and sign-up forms as partial views for the login modal. It does not authenticate
/// anyone: the browser posts the credentials straight to the gateway (Identity service) and keeps the token
/// itself. The view models are here only to drive client-side validation messages.
/// </summary>
public class AccountController : Controller
{
    // Login is handled by the modal, but the ViewModel drives validation.
    [HttpGet]
    public IActionResult Login()
    {
        return PartialView("~/Views/Shared/_LoginModal.cshtml", new LoginViewModel());
    }

    [HttpGet]
    public IActionResult Register()
    {
        return PartialView("~/Views/Shared/_LoginModal.cshtml", new RegisterViewModel());
    }
}