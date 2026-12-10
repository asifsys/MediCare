using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

/// <summary>
/// Page shells for the examination workflow. They contain no logic: each page's JavaScript loads its data from
/// the gateway after sign-in, and Examination.Api decides who may see or do what.
/// </summary>
public class ExaminationsController : Controller
{
    /// <summary>List of examinations (role-aware: doctor, QA, admin, patient).</summary>
    public IActionResult Index() => View();

    /// <summary>Doctor's examination form (/Examinations/Edit/{id}).</summary>
    public IActionResult Edit(Guid id) => View();

    /// <summary>Details + QA review + payment (/Examinations/Review/{id}).</summary>
    public IActionResult Review(Guid id) => View();

    /// <summary>Printable final report (/Examinations/Report/{id}).</summary>
    public IActionResult Report(Guid id) => View();

    /// <summary>Monthly examinations per doctor, with Excel download.</summary>
    public IActionResult Reports() => View();
}
