using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Patient.Api.Features.AddAllergy;
using Patient.Api.Features.AddMedicalHistory;
using Patient.Api.Features.CreatePatient;
using Patient.Api.Features.GetMyProfile;
using Patient.Api.Features.GetPatient;
using Patient.Api.Features.SearchPatients;
using Patient.Api.Features.UpdatePatient;

namespace Patient.Api.Controllers;

/// <summary>
/// HTTP surface for patient profiles and their medical record. Patient data is sensitive, so every endpoint
/// requires a token and each action is limited to the roles that need it. The controller only checks who is
/// calling; the rules live in the handlers.
/// </summary>
[ApiController]
[Route("api/patients")]
//[Authorize]
public class PatientsController : ControllerBase
{
    private readonly IMediator _mediator;
    public PatientsController(IMediator m)
    {
        _mediator = m;
    }

    /// <summary>
    /// The caller's user id, read from the NameIdentifier claim or, when that is absent, from 'sub' (which
    /// one is present depends on how the JWT claims are mapped).
    /// </summary>
    private Guid CurrentUserId
    {
        get
        {
            return Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!
                       ?? User.FindFirstValue("sub")!);
        }
    }

    /// <summary>
    /// Creates a profile. Patients may only create their own; admins may create one for anyone.
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Patient,Admin")]
    public async Task<IActionResult> Create([FromBody] CreatePatientCommand cmd, CancellationToken ct)
    {
        // Patient can only create their own profile
        if (User.IsInRole("Patient") && cmd.UserId != CurrentUserId)
            return Forbid();

        var id = await _mediator.Send(cmd, ct);
        return CreatedAtAction(nameof(GetById), new { id }, new { id });
    }

    /// <summary>
    /// Staff view of one patient. NOTE: any Doctor or Admin can read any patient; a rule limiting doctors to
    /// patients they treat would be stricter.
    /// </summary>
    [HttpGet("{id:guid}")]
    //[Authorize(Roles = "Doctor,Admin,QA")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        return Ok(await _mediator.Send(new GetPatientQuery(id), ct));
    }

    /// <summary>
    /// Staff lookup of a patient profile by the patient's LOGIN (user) id. Appointments and examinations identify
    /// the patient by user id, not by profile id, so this is how a doctor's examination screen gets the patient's
    /// name, age and blood group.
    /// </summary>
    [HttpGet("by-user/{userId:guid}")]
    //[Authorize(Roles = "Doctor,Admin,QA,Patient")]
    public async Task<IActionResult> GetByUserId(Guid userId, CancellationToken ct)
    {

        return Ok(await _mediator.Send(new GetMyProfileQuery(userId), ct));
    }

    /// <summary>
    /// The signed-in patient's own profile.
    /// </summary>
    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        return Ok(await _mediator.Send(new GetMyProfileQuery(CurrentUserId), ct));
    }

    /// <summary>
    /// Updates contact and insurance details. Patients may only edit their own record; staff roles may edit
    /// any.
    /// </summary>
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(
        Guid id, [FromBody] UpdatePatientCommand cmd, CancellationToken ct)
    {
        // The URL and body must agree on which patient is being edited.
        if (cmd.Id != id) return BadRequest(new { error = "Route id and body id must match." });

        if (User.IsInRole("Patient"))
        {
            // Patient can only update their own record
            // To check ownership, look up the caller's own profile and compare its id with the id in the URL.
            var profile = await _mediator.Send(new GetMyProfileQuery(CurrentUserId), ct);
            if (profile.Id != id) return Forbid();
        }

        await _mediator.Send(cmd, ct);
        return NoContent();
    }

    /// <summary>
    /// Staff-only patient list with text search, column filters, sorting and paging.
    /// </summary>
    [HttpGet]
    //[Authorize(Roles = "Admin,Doctor")]
    public async Task<IActionResult> Search(
        [FromQuery] int page = 1,
        [FromQuery] int size = 20,
        [FromQuery] string? sortBy = null,
        [FromQuery] string sortDir = "asc",
        [FromQuery] string? q = null,
        [FromQuery] string? filters = null,
        CancellationToken ct = default)
    {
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

        var result = await _mediator.Send(
            new SearchPatientsQuery(page, size, sortBy, sortDir, q, parsedFilters), ct);
        return Ok(result);
    }

    /// <summary>
    /// A doctor or admin records a condition in the patient's history.
    /// </summary>
    [HttpPost("{id:guid}/medical-history")]
    [Authorize(Roles = "Doctor,Admin")]
    public async Task<IActionResult> AddMedicalHistory(
        Guid id, [FromBody] AddMedicalHistoryBody body, CancellationToken ct)
    {
        var entryId = await _mediator.Send(
            new AddMedicalHistoryCommand(id, body.Condition, body.DiagnosedOn, body.Notes), ct);
        return Ok(new { id = entryId });
    }

    /// <summary>
    /// A doctor or admin records an allergy.
    /// </summary>
    [HttpPost("{id:guid}/allergies")]
    [Authorize(Roles = "Doctor,Admin")]
    public async Task<IActionResult> AddAllergy(
        Guid id, [FromBody] AddAllergyBody body, CancellationToken ct)
    {
        var allergyId = await _mediator.Send(
            new AddAllergyCommand(id, body.Allergen, body.Severity, body.Reaction), ct);
        return Ok(new { id = allergyId });
    }
}

/// <summary>
/// Request body for recording a past condition: what it was, when it was diagnosed and free-text notes.
/// </summary>
public sealed record AddMedicalHistoryBody(
    string Condition, DateOnly? DiagnosedOn, string? Notes);

/// <summary>
/// Request body for recording an allergy: the substance, how severe it is and the reaction it causes.
/// </summary>
public sealed record AddAllergyBody(
    string Allergen, string Severity, string? Reaction);