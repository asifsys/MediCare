using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

/// <summary>Page shell for the video consultation room (/Telehealth/Room/{appointmentId}).</summary>
public class TelehealthController : Controller
{
    public IActionResult Room(Guid id) => View();
}
