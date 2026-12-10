using Appointment.Api.Domain;
using Examination.Api.Contracts;
using Examination.Api.Domain;
using Examination.Api.Infrastructure;
using Examination.Api.Infrastructure.Clients;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Examination.Api.Controllers;

/// <summary>
/// The examination workflow. Who may do what:
///   Doctor  - start, edit and submit THEIR OWN examinations.
///   QA      - review submitted examinations: approve (-> payment) or return to the doctor with a comment.
///   Admin   - everything QA can do, plus read all and record payment.
///   Patient - read only their own, and the clinical content only after the examination is Finalized.
/// Role names come from the JWT issued by Identity.Api.
/// </summary>
[ApiController]
[Route("api/examinations")]
//[Authorize]
public class ExaminationsController : ControllerBase
{
    private readonly ExaminationDbContext _db;
    private readonly IAppointmentClient _appointments;
    private readonly IPatientClient _patients;
    private readonly ILogger<ExaminationsController> _log;
    private readonly INotifyClient _notify;

    public ExaminationsController(
        ExaminationDbContext db, IAppointmentClient appointments, IPatientClient patients,
        ILogger<ExaminationsController> log, INotifyClient notify)
    {
        _db = db;
        _appointments = appointments;
        _patients = patients;
        _log = log;
        _notify = notify;
    }

    private Guid UserId
    {
        get
        {
            return Guid.TryParse(User.FindFirstValue("sub"), out var id) ? id : Guid.Empty;
        }
    }

    private string Role
    {
        get
        {
            return User.FindFirstValue(ClaimTypes.Role) ?? "";
        }
    }

    private Actor Me
    {
        get
        {
            return new Actor(UserId, User.FindFirstValue("name") ?? Role, Role);
        }
    }

    private static object Err(string message)
    {
        return new { error = new { message } };
    }

    private bool CanView(ExaminationRecord e)
    {
        return Role switch
        {
            "Admin" or "QA" => true,
            "Doctor" => e.DoctorId == UserId,
            "Patient" => e.PatientId == UserId,
            _ => false
        };
    }

    /// <summary>Patients only see clinical content once the examination is final; staff always see it.</summary>
    private bool ShowClinical(ExaminationRecord e)
    {
        return Role != "Patient" || e.Status == ExaminationStatus.Finalized;
    }

    private Task<ExaminationRecord?> LoadAsync(Guid id, CancellationToken ct)
    {
        return _db.Examinations.Include(x => x.History).FirstOrDefaultAsync(x => x.Id == id, ct);
    }

    // ---- Read --------------------------------------------------------------------------------------------

    /// <summary>
    /// List examinations visible to the caller, newest first. Doctors see their own; patients see their own that
    /// are awaiting payment or final; QA and Admin see everything. Optional ?status= filter.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] ExaminationStatus? status, [FromQuery] int page = 1, [FromQuery] int size = 25, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        size = Math.Clamp(size, 1, 100);

        IQueryable<ExaminationRecord> q = _db.Examinations.AsNoTracking();
        if (Role == "Doctor") q = q.Where(e => e.DoctorId == UserId);
        else if (Role == "Patient")
            q = q.Where(e => e.PatientId == UserId
                             && (e.Status == ExaminationStatus.PaymentPending || e.Status == ExaminationStatus.Finalized));
        else if (Role != "Admin" && Role != "QA") return Forbid();

        if (status.HasValue) q = q.Where(e => e.Status == status.Value);

        var total = await q.CountAsync(ct);
        var rows = await q.OrderByDescending(e => e.StartedAtUtc).Skip((page - 1) * size).Take(size).ToListAsync(ct);
        var items = rows.Select(e => ExaminationSummaryDto.From(e, ShowClinical(e))).ToList();
        return Ok(new { items, total, page, size });
    }

    /// <summary>
    /// Bills (the Billing page). A bill exists once QA has approved the examination: "Issued" until payment is
    /// recorded, then "Paid". Patients see their own, doctors the bills of their own examinations, QA and Admin all.
    /// </summary>
    [HttpGet("bills")]
    public async Task<IActionResult> Bills(
        [FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int size = 20, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        size = Math.Clamp(size, 1, 100);

        IQueryable<ExaminationRecord> q = _db.Examinations.AsNoTracking()
            .Where(e => e.Status == ExaminationStatus.PaymentPending || e.Status == ExaminationStatus.Finalized);
        if (Role == "Doctor") q = q.Where(e => e.DoctorId == UserId);
        else if (Role == "Patient") q = q.Where(e => e.PatientId == UserId);
        else if (Role != "Admin" && Role != "QA") return Forbid();

        if (string.Equals(status, "Issued", StringComparison.OrdinalIgnoreCase)) q = q.Where(e => e.Status == ExaminationStatus.PaymentPending);
        else if (string.Equals(status, "Paid", StringComparison.OrdinalIgnoreCase)) q = q.Where(e => e.Status == ExaminationStatus.Finalized);

        var total = await q.CountAsync(ct);
        var rows = await q.OrderByDescending(e => e.UpdatedAtUtc).Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return Ok(new { items = rows.Select(BillDto.From).ToList(), total, page, size });
    }

    /// <summary>One examination with its audit trail.</summary>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var e = await LoadAsync(id, ct);
        if (e is null) return NotFound(Err("Examination not found."));
        if (!CanView(e)) return Forbid();
        return Ok(ExaminationDto.From(e, ShowClinical(e)));
    }

    /// <summary>The examination of an appointment, or 404 when none has been started yet.</summary>
    [HttpGet("by-appointment/{appointmentId:guid}")]
    public async Task<IActionResult> GetByAppointment(Guid appointmentId, CancellationToken ct)
    {
        var e = await _db.Examinations.Include(x => x.History).FirstOrDefaultAsync(x => x.AppointmentId == appointmentId, ct);
        if (e is null) return NotFound(Err("No examination has been started for this appointment."));
        if (!CanView(e)) return Forbid();
        return Ok(ExaminationDto.From(e, ShowClinical(e)));
    }

    /// <summary>
    /// The final report. Available only when the examination is Finalized (QA-approved and paid); this is the
    /// document the patient receives.
    /// </summary>
    [HttpGet("{id:guid}/report")]
    public async Task<IActionResult> Report(Guid id, CancellationToken ct)
    {
        var e = await LoadAsync(id, ct);
        if (e is null) return NotFound(Err("Examination not found."));
        if (!CanView(e)) return Forbid();
        if (e.Status != ExaminationStatus.Finalized)
            return Conflict(Err("The final report is available after QA approval and payment."));
        return Ok(ExaminationDto.From(e, true));
    }

    // ---- Doctor ------------------------------------------------------------------------------------------

    /// <summary>
    /// A doctor starts the examination of one of their appointments (physical or telehealth). Starting twice
    /// returns the same examination. The appointment is moved to InProgress.
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Doctor")]
    public async Task<IActionResult> Start([FromBody] StartExaminationRequest request, CancellationToken ct)
    {
        var existing = await _db.Examinations.Include(x => x.History).FirstOrDefaultAsync(x => x.AppointmentId == request.AppointmentId, ct);
        if (existing is not null)
            return existing.DoctorId == UserId ? Ok(ExaminationDto.From(existing, true)) : Forbid();

        var appt = await _appointments.GetAsync(request.AppointmentId, ct);
        if (appt is null) return NotFound(Err("Appointment not found."));
        if (appt.DoctorId != UserId) return Forbid();
        if (appt.Status is AppointmentStatus.Cancelled or AppointmentStatus.NoShow or AppointmentStatus.Completed)
            return Conflict(Err("A " + appt.Status + " appointment cannot be examined."));

        if (!await _appointments.StartAsync(appt.Id, ct))
            return Conflict(Err("The appointment could not be started. Check its status on the Appointments page."));

        var patientName = await _patients.GetNameAsync(appt.PatientId, ct);
        //var mode = string.Equals(appt.Type, "Video", StringComparison.OrdinalIgnoreCase) ? ExaminationMode.Virtual : ExaminationMode.Physical;
        var mode = appt.Type == AppointmentType.Video ? ExaminationMode.Virtual : ExaminationMode.Physical;

        var e = ExaminationRecord.Start(
            appt.Id, appt.PatientId, patientName ?? "Patient", UserId, Me.Name, mode,
            appt.ScheduledAtUtc, appt.ConsultationFee, DateTime.UtcNow);
        _db.Examinations.Add(e);
        await _db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Get), new { id = e.Id }, ExaminationDto.From(e, true));
    }

    /// <summary>Saves the doctor's notes (allowed while Draft or returned by QA).</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Doctor")]
    public async Task<IActionResult> Save(Guid id, [FromBody] ClinicalData data, CancellationToken ct)
    {
        var e = await LoadAsync(id, ct);
        if (e is null) return NotFound(Err("Examination not found."));
        if (e.DoctorId != UserId) return Forbid();
        e.UpdateClinical(data, DateTime.UtcNow);
        await _db.SaveChangesAsync(ct);
        return Ok(ExaminationDto.From(e, true));
    }

    /// <summary>The doctor submits the examination to QA.</summary>
    [HttpPost("{id:guid}/submit")]
    [Authorize(Roles = "Doctor")]
    public async Task<IActionResult> Submit(Guid id, CancellationToken ct)
    {
        var e = await LoadAsync(id, ct);
        if (e is null) return NotFound(Err("Examination not found."));
        if (e.DoctorId != UserId) return Forbid();
        e.Submit(Me, DateTime.UtcNow);
        await _db.SaveChangesAsync(ct);
        return Ok(ExaminationDto.From(e, true));
    }

    // ---- QA ----------------------------------------------------------------------------------------------

    /// <summary>QA confirms the examination is correct and complete. It then waits for payment.</summary>
    [HttpPost("{id:guid}/qa/approve")]
    [Authorize(Roles = "QA,Admin")]
    public async Task<IActionResult> Approve(Guid id, [FromBody] QaApproveRequest request, CancellationToken ct)
    {
        var e = await LoadAsync(id, ct);
        if (e is null) return NotFound(Err("Examination not found."));
        e.QaApprove(Me, request.ComplaintVerified, request.VitalsVerified, request.DiagnosisVerified, request.PlanVerified, request.Comments, request.AmountDue, DateTime.UtcNow);
        await _db.SaveChangesAsync(ct);

        await _notify.SendAsync(e.PatientId, "Bill issued",
            $"Your examination with {e.DoctorName} was approved. Bill {BillDto.NumberFor(e)}: amount due {e.AmountDue:0.00}. Pay at the billing desk to receive your report.",
            "Billing", "/Billing", ct);
        return Ok(ExaminationDto.From(e, true));
    }

    /// <summary>QA sends the examination back to the doctor with a mandatory comment.</summary>
    [HttpPost("{id:guid}/qa/return")]
   // [Authorize(Roles = "QA,Admin")]
    public async Task<IActionResult> Return(Guid id, [FromBody] QaReturnRequest request, CancellationToken ct)
    {
        var e = await LoadAsync(id, ct);
        if (e is null) return NotFound(Err("Examination not found."));
        e.QaReturn(Me, request.Comments, DateTime.UtcNow);
        await _db.SaveChangesAsync(ct);

        await _notify.SendAsync(e.DoctorId, "Examination returned by QA",
            $"The examination of {e.PatientName} needs corrections: {e.QaComments}", "Examination", "/Examinations/Edit/" + e.Id, ct);
        return Ok(ExaminationDto.From(e, true));
    }

    // ---- Payment -> final report -------------------------------------------------------------------------

    /// <summary>
    /// Records that the patient has paid. This finalises the examination, generates the report number and marks
    /// the appointment Completed.
    /// NOTE: payment is recorded by staff (cash desk / reconciled gateway reference). Connecting a live card
    /// gateway (Payment.Api / Stripe webhook) would call this same domain method automatically.
    /// </summary>
    [HttpPost("{id:guid}/payment")]
    [Authorize(Roles = "Admin,QA")]
    public async Task<IActionResult> Pay(Guid id, [FromBody] PaymentRequest request, CancellationToken ct)
    {
        var e = await LoadAsync(id, ct);
        if (e is null) return NotFound(Err("Examination not found."));
        e.RecordPayment(Me, request.Amount, request.Method, request.Reference, DateTime.UtcNow);
        await _db.SaveChangesAsync(ct);

        // Closing the appointment is secondary: the examination is already final. Log and carry on if it fails.
        try
        {
            if (!await _appointments.CompleteAsync(e.AppointmentId, ct))
                _log.LogWarning("Appointment {AppointmentId} could not be marked Completed", e.AppointmentId);
        }
        catch (UpstreamException ex)
        {
            _log.LogWarning(ex, "Appointment {AppointmentId} could not be marked Completed", e.AppointmentId);
        }


        await _notify.SendAsync(e.PatientId, "Your examination report is ready",
            $"Payment received. Report {e.ReportNumber} from {e.DoctorName} is now available.", "Report", "/Examinations/Report/" + e.Id, ct);
        await _notify.SendAsync(e.DoctorId, "Examination finalised",
            $"The examination of {e.PatientName} is final (report {e.ReportNumber}).", "Examination", "/Examinations/Report/" + e.Id, ct);
        return Ok(ExaminationDto.From(e, true));
    }
}
