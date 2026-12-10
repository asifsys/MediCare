using Microsoft.AspNetCore.Mvc;
using MediCare.Web.Models.Doctors;

namespace MediCare.Web.Controllers;

/// <summary>
/// Serves the doctor directory and Admin doctor-management views. Browser API requests use
/// the shared Api client so the current bearer token is forwarded to protected endpoints.
/// </summary>
public class DoctorsController : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new CreateDoctorViewModel());
    }

    [HttpGet]
    public IActionResult Edit(Guid id)
    {
        return View(new EditDoctorViewModel { Id = id });
    }
}
