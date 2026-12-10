using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Report.Api.Domain;
using Report.Api.Features.DeleteReport;
using Report.Api.Features.DownloadReport;
using Report.Api.Features.GetReport;
using Report.Api.Features.ListReports;
using Report.Api.Features.ShareReport;
using Report.Api.Features.UploadReport;

namespace Report.Api.Controllers;

/// <summary>
/// HTTP surface for medical reports (lab results, prescriptions, radiology, discharge papers). Reports are
/// sensitive, so every endpoint needs a login, and uploading is limited to doctors and admins. The detailed
/// access rules are in the handlers.
/// </summary>
[ApiController]
[Route("api/reports")]
[Authorize]
public class ReportsController : ControllerBase
{
    private readonly IMediator _mediator;
    public ReportsController(IMediator m)
    {
        _mediator = m;
    }

    /// <summary>
    /// The caller's user id from the token's 'sub' claim; a token without it is rejected.
    /// </summary>
    private Guid CurrentUserId
    {
        get
        {
            return Guid.Parse(User.FindFirstValue("sub")
                ?? throw new UnauthorizedAccessException("Missing sub claim."));
        }
    }

    /// <summary>
    /// The caller's role from the token, defaulting to the least privileged role (Patient).
    /// </summary>
    private string CurrentRole
    {
        get
        {
            return User.FindFirstValue(ClaimTypes.Role) ?? "Patient";
        }
    }

    // ------------------------------------------------------------
    // Upload (Doctor or Admin only)
    // ------------------------------------------------------------
    /// <summary>
    /// Doctors and admins upload a report file (up to 50 MB) for a patient. NOTE: when an admin uploads, no
    /// doctor id is set and the domain rejects it, so only doctors can upload successfully today.
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Doctor,Admin")]
    [RequestSizeLimit(50_000_000)]   // 50 MB
    public async Task<IActionResult> Upload(
        [FromForm] Guid patientId,
        [FromForm] Guid? appointmentId,
        [FromForm] ReportType type,
        [FromForm] string title,
        [FromForm] string? summary,
        [FromForm] bool isConfidential,
        IFormFile file,
        CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { error = "File is required." });

        // Doctor can only upload under their own identity
        // A doctor's report is always attributed to the doctor who is logged in, never to an id chosen by the
        // client.
        var doctorId = CurrentRole == "Doctor" ? CurrentUserId : Guid.Empty;

        await using var stream = file.OpenReadStream();
        var id = await _mediator.Send(new UploadReportCommand(
            PatientId: patientId,
            DoctorId: doctorId,
            AppointmentId: appointmentId,
            Type: type,
            Title: title,
            Summary: summary,
            IsConfidential: isConfidential,
            FileStream: stream,
            FileName: file.FileName,
            MimeType: file.ContentType ?? "application/octet-stream",
            SizeBytes: file.Length), ct);

        return Ok(new { id });
    }

    // ------------------------------------------------------------
    // Get by id
    // ------------------------------------------------------------
    /// <summary>
    /// Returns a report's details. NOTE: it requires a login but does not check that the caller may see this
    /// report; the file download does check.
    /// </summary>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        return Ok(await _mediator.Send(new GetReportQuery(id), ct));
    }

    // ------------------------------------------------------------
    // Download the file
    // ------------------------------------------------------------
    /// <summary>
    /// Streams the report file after the handler confirms the caller is allowed to open it.
    /// </summary>
    [HttpGet("{id:guid}/download")]
    public async Task<IActionResult> Download(Guid id, CancellationToken ct)
    {
        var result = await _mediator.Send(
            new DownloadReportQuery(id, CurrentUserId, CurrentRole), ct);

        return File(result.Content, result.MimeType, result.FileName);
    }

    // ------------------------------------------------------------
    // List / search with dynamic grid support
    // ------------------------------------------------------------
    /// <summary>
    /// Lists reports. Patients see only their own and doctors only the ones they authored.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] Guid? patientId = null,
        [FromQuery] Guid? doctorId = null,
        [FromQuery] string? type = null,
        [FromQuery] DateTime? fromUtc = null,
        [FromQuery] DateTime? toUtc = null,
        [FromQuery] int page = 1,
        [FromQuery] int size = 20,
        [FromQuery] string? sortBy = null,
        [FromQuery] string sortDir = "desc",
        [FromQuery] string? q = null,
        [FromQuery] string? filters = null,
        CancellationToken ct = default)
    {
        // Role-based filtering
        // Patients are forced to their own id and doctors to their own, so passing someone else's id in the
        // query has no effect.
        if (CurrentRole == "Patient") patientId = CurrentUserId;
        if (CurrentRole == "Doctor") doctorId = CurrentUserId;

        // The grid sends column filters as a JSON string in the query. Parse it safely and answer 400 for bad
        // JSON instead of failing with a 500.
        Dictionary<string, string>? parsedFilters = null;
        if (!string.IsNullOrWhiteSpace(filters))
        {
            try
            {
                parsedFilters = System.Text.Json.JsonSerializer
                    .Deserialize<Dictionary<string, string>>(filters);
            }
            catch
            {
                return BadRequest(new { error = "Invalid filters JSON." });
            }
        }

        return Ok(await _mediator.Send(new ListReportsQuery(
            patientId, doctorId, type, fromUtc, toUtc,
            page, size, sortBy, sortDir, q, parsedFilters), ct));
    }

    // ------------------------------------------------------------
    // Share
    // ------------------------------------------------------------
    /// <summary>
    /// A patient gives another user access to one of their reports.
    /// </summary>
    [HttpPost("{id:guid}/share")]
    public async Task<IActionResult> Share(
        Guid id, [FromBody] ShareBody body, CancellationToken ct)
    {
        var shareId = await _mediator.Send(
            new ShareReportCommand(id, CurrentUserId, body.SharedWithUserId, body.ExpiresAtUtc),
            ct);
        return Ok(new { shareId });
    }

    // ------------------------------------------------------------
    // Delete
    // ------------------------------------------------------------
    /// <summary>
    /// Deletes a report; the handler limits it to the authoring doctor or an admin.
    /// </summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Doctor,Admin")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _mediator.Send(
            new DeleteReportCommand(id, CurrentUserId, CurrentRole), ct);
        return NoContent();
    }
}

/// <summary>
/// Request body for sharing a report: who gets access and an optional expiry time.
/// </summary>
public sealed record ShareBody(Guid SharedWithUserId, DateTime? ExpiresAtUtc);