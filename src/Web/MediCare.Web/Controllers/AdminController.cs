using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

public sealed class AdminController : Controller
{
    public IActionResult Index() => View();
    public IActionResult Logs() => View();
}
