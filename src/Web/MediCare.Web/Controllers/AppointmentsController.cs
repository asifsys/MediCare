using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

/// <summary>
/// Serves the appointments page shell. It has no logic: the page's JavaScript loads the data from the gateway
/// after the user signs in.
/// </summary>
public class AppointmentsController : Controller
{
    public IActionResult Index()
    {
        return View();
    }

    /// <summary>Patient booking screen: choose a doctor, a real free slot and the visit type.</summary>
    public IActionResult Book()
    {
        return View();
    }
}