
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

/// <summary>
/// Serves the medical reports page shell. Report data and file downloads go straight to the Report service
/// through the gateway, where the access rules are enforced.
/// </summary>
public class ReportsController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}