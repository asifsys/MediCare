using System.Security.Claims;
using Examination.Api.Domain;
using Examination.Api.Infrastructure;
using Examination.Api.Reporting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Examination.Api.Controllers;

/// <summary>
/// Management reports: how many examinations each doctor conducted in a month, split by mode and status, with an
/// Excel download. A doctor sees only their own row; Admin and QA see every doctor.
/// </summary>
[ApiController]
[Route("api/examinations/reports")]
[Authorize(Roles = "Doctor,Admin,QA")]
public class ExaminationReportsController : ControllerBase
{
    private readonly ExaminationDbContext _db;

    public ExaminationReportsController(ExaminationDbContext db)
    {
        _db = db;
    }

    /// <summary>JSON version of the monthly report (what the Reports page shows).</summary>
    [HttpGet("doctors/monthly")]
    public async Task<IActionResult> Monthly([FromQuery] int year, [FromQuery] int month, [FromQuery] int tz = 0, CancellationToken ct = default)
    {
        var invalid = Validate(year, month, tz);
        if (invalid is not null) return invalid;
        return Ok(await BuildAsync(year, month, tz, ct));
    }

    /// <summary>The same report as an Excel workbook (sheets: Doctor Summary, Examinations).</summary>
    [HttpGet("doctors/monthly/export")]
    public async Task<IActionResult> Export([FromQuery] int year, [FromQuery] int month, [FromQuery] int tz = 0, CancellationToken ct = default)
    {
        var invalid = Validate(year, month, tz);
        if (invalid is not null) return invalid;

        var report = await BuildAsync(year, month, tz, ct);
        var bytes = ExcelReportBuilder.Build(report);
        return File(
            bytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"doctor-examinations-{year}-{month:00}.xlsx");
    }

    private IActionResult? Validate(int year, int month, int tz)
    {
        if (year < 2000 || year > 2100 || month < 1 || month > 12 || tz < -840 || tz > 840)
            return BadRequest(new { error = new { message = "year (2000-2100), month (1-12) and a valid tz offset in minutes are required." } });
        return null;
    }

    private async Task<DoctorMonthlyReport> BuildAsync(int year, int month, int tz, CancellationToken ct)
    {
        var (fromUtc, toUtc) = DoctorMonthlyReport.MonthRange(year, month, tz);
        IQueryable<ExaminationRecord> q = _db.Examinations.AsNoTracking()
            .Where(e => e.StartedAtUtc >= fromUtc && e.StartedAtUtc < toUtc);

        if (User.FindFirstValue(ClaimTypes.Role) == "Doctor")
        {
            var me = Guid.TryParse(User.FindFirstValue("sub"), out var id) ? id : Guid.Empty;
            q = q.Where(e => e.DoctorId == me);
        }

        var rows = await q.ToListAsync(ct);
        return DoctorMonthlyReport.Build(year, month, tz, rows, DateTime.UtcNow);
    }
}
