using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

/// <summary>
/// Serves the notifications page shell. The inbox and live updates come from the Notification service through
/// the gateway.
/// </summary>
public class NotificationsController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}