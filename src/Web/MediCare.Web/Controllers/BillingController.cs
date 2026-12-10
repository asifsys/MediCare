using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

/// <summary>
/// Serves the billing and invoices page shell. The data is loaded by the page's JavaScript from the gateway.
/// </summary>
public class BillingController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}