namespace Examination.Api.Domain;

/// <summary>
/// Where an examination is in its life. The only legal moves are listed in <see cref="ExaminationWorkflow"/>.
///
///   Draft ──submit──► SubmittedForQa ──QA approves──► PaymentPending ──payment recorded──► Finalized
///     ▲                    │
///     └──── QaReturned ◄───┘  (QA found a problem; the doctor corrects it and submits again)
/// </summary>
public enum ExaminationStatus
{
    Draft = 0,
    SubmittedForQa = 1,
    QaReturned = 2,
    PaymentPending = 3,
    Finalized = 4
}

/// <summary>Whether the patient was examined in person or over the telehealth video call.</summary>
public enum ExaminationMode
{
    Physical = 0,
    Virtual = 1
}

/// <summary>Raised when an action is not allowed in the examination's current state (HTTP 409).</summary>
public sealed class WorkflowException : Exception
{
    public WorkflowException(string message) : base(message) { }
}

/// <summary>Raised when submitted clinical data is missing or out of range (HTTP 400).</summary>
public sealed class ExaminationValidationException : Exception
{
    public ExaminationValidationException(string message) : base(message) { }
}

/// <summary>Who performed an action; stored on every status change so the trail is auditable.</summary>
public sealed record Actor(Guid Id, string Name, string Role);

/// <summary>The legal status transitions. Kept in one table so the rules are easy to read and to unit-test.</summary>
public static class ExaminationWorkflow
{
    public static readonly IReadOnlyDictionary<ExaminationStatus, ExaminationStatus[]> Allowed =
        new Dictionary<ExaminationStatus, ExaminationStatus[]>
        {
            [ExaminationStatus.Draft] = new[] { ExaminationStatus.SubmittedForQa },
            [ExaminationStatus.SubmittedForQa] = new[] { ExaminationStatus.PaymentPending, ExaminationStatus.QaReturned },
            [ExaminationStatus.QaReturned] = new[] { ExaminationStatus.SubmittedForQa },
            [ExaminationStatus.PaymentPending] = new[] { ExaminationStatus.Finalized },
            [ExaminationStatus.Finalized] = Array.Empty<ExaminationStatus>()
        };

    public static bool CanMove(ExaminationStatus from, ExaminationStatus to)
    {
        return Allowed.TryGetValue(from, out var next) && next.Contains(to);
    }
}

/// <summary>The clinical content a doctor fills in. Everything is optional while the examination is a draft.</summary>
public sealed class ClinicalData
{
    public string? ChiefComplaint { get; set; }
    public string? HistoryOfPresentIllness { get; set; }

    public int? BloodPressureSystolic { get; set; }
    public int? BloodPressureDiastolic { get; set; }
    public int? HeartRate { get; set; }
    public int? RespiratoryRate { get; set; }
    public decimal? TemperatureCelsius { get; set; }
    public int? OxygenSaturation { get; set; }
    public decimal? WeightKg { get; set; }
    public decimal? HeightCm { get; set; }

    public string? PhysicalFindings { get; set; }
    public string? Diagnosis { get; set; }
    public string? TreatmentPlan { get; set; }
    public string? FinalSuggestion { get; set; }

    public bool RevisitRequired { get; set; }
    public DateTime? RevisitDate { get; set; }
    public string? FollowUpNotes { get; set; }
}

/// <summary>One row in an examination's audit trail.</summary>
public class ExaminationStatusLog
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid ExaminationId { get; private set; }
    public ExaminationStatus? FromStatus { get; private set; }
    public ExaminationStatus ToStatus { get; private set; }
    public Guid ActorId { get; private set; }
    public string ActorName { get; private set; } = "";
    public string ActorRole { get; private set; } = "";
    public string? Note { get; private set; }
    public DateTime AtUtc { get; private set; }

    private ExaminationStatusLog() { }

    internal ExaminationStatusLog(Guid examinationId, ExaminationStatus? from, ExaminationStatus to, Actor actor, string? note, DateTime now)
    {
        ExaminationId = examinationId;
        FromStatus = from;
        ToStatus = to;
        ActorId = actor.Id;
        ActorName = actor.Name;
        ActorRole = actor.Role;
        Note = note;
        AtUtc = now;
    }
}

/// <summary>
/// One doctor's examination of one patient for one appointment, from first note to final report.
/// All business rules live here (not in the controller) so they apply no matter how the object is reached.
/// </summary>
public class ExaminationRecord
{
    public static readonly string[] PaymentMethods = { "Cash", "Card", "UPI", "Online", "Insurance" };

    public Guid Id { get; private set; } = Guid.NewGuid();
    /// <summary>Public number printed on the final report. Assigned when the examination is finalised.</summary>
    public string? ReportNumber { get; private set; }

    // ---- Who, when, how ---------------------------------------------------------------------------------
    public Guid AppointmentId { get; private set; }
    public Guid PatientId { get; private set; }          // the patient's login (user) id, as in the appointment
    public string PatientName { get; private set; } = "";
    public Guid DoctorId { get; private set; }           // the doctor's login (user) id, as in the appointment
    public string DoctorName { get; private set; } = "";
    public ExaminationMode Mode { get; private set; }
    public DateTime AppointmentScheduledAtUtc { get; private set; }
    public DateTime StartedAtUtc { get; private set; }
    public DateTime? EndedAtUtc { get; private set; }
    public int? DurationMinutes { get; private set; }
    public ExaminationStatus Status { get; private set; }

    // ---- Clinical content -------------------------------------------------------------------------------
    public string? ChiefComplaint { get; private set; }
    public string? HistoryOfPresentIllness { get; private set; }
    public int? BloodPressureSystolic { get; private set; }
    public int? BloodPressureDiastolic { get; private set; }
    public int? HeartRate { get; private set; }
    public int? RespiratoryRate { get; private set; }
    public decimal? TemperatureCelsius { get; private set; }
    public int? OxygenSaturation { get; private set; }
    public decimal? WeightKg { get; private set; }
    public decimal? HeightCm { get; private set; }
    public string? PhysicalFindings { get; private set; }
    public string? Diagnosis { get; private set; }
    public string? TreatmentPlan { get; private set; }
    public string? FinalSuggestion { get; private set; }
    public bool RevisitRequired { get; private set; }
    public DateTime? RevisitDate { get; private set; }
    public string? FollowUpNotes { get; private set; }

    // ---- QA review --------------------------------------------------------------------------------------
    public Guid? QaReviewerId { get; private set; }
    public string? QaReviewerName { get; private set; }
    public DateTime? QaReviewedAtUtc { get; private set; }
    public string? QaComments { get; private set; }
    public bool QaComplaintVerified { get; private set; }
    public bool QaVitalsVerified { get; private set; }
    public bool QaDiagnosisVerified { get; private set; }
    public bool QaPlanVerified { get; private set; }

    // ---- Payment ----------------------------------------------------------------------------------------
    public decimal AmountDue { get; private set; }
    public decimal? AmountPaid { get; private set; }
    public string? PaymentMethod { get; private set; }
    public string? PaymentReference { get; private set; }
    public DateTime? PaidAtUtc { get; private set; }
    public string? PaymentRecordedBy { get; private set; }
    public DateTime? FinalizedAtUtc { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }
    public byte[] RowVersion { get; private set; } = Array.Empty<byte>();

    public List<ExaminationStatusLog> History { get; private set; } = new();

    private ExaminationRecord() { }

    /// <summary>Starts a new examination in Draft for an appointment.</summary>
    public static ExaminationRecord Start(
        Guid appointmentId, Guid patientId, string patientName, Guid doctorId, string doctorName,
        ExaminationMode mode, DateTime scheduledAtUtc, decimal amountDue, DateTime now)
    {
        var e = new ExaminationRecord
        {
            AppointmentId = appointmentId,
            PatientId = patientId,
            PatientName = string.IsNullOrWhiteSpace(patientName) ? "Patient" : patientName.Trim(),
            DoctorId = doctorId,
            DoctorName = string.IsNullOrWhiteSpace(doctorName) ? "Doctor" : doctorName.Trim(),
            Mode = mode,
            AppointmentScheduledAtUtc = scheduledAtUtc,
            StartedAtUtc = now,
            AmountDue = amountDue < 0 ? 0 : amountDue,
            Status = ExaminationStatus.Draft,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        e.History.Add(new ExaminationStatusLog(e.Id, null, ExaminationStatus.Draft,
            new Actor(doctorId, e.DoctorName, "Doctor"), "Examination started (" + mode + ")", now));
        return e;
    }

    // ---- Doctor: write the examination ------------------------------------------------------------------

    /// <summary>Saves the doctor's notes. Allowed only while the examination is a draft or was returned by QA.</summary>
    public void UpdateClinical(ClinicalData d, DateTime now)
    {
        if (Status is not (ExaminationStatus.Draft or ExaminationStatus.QaReturned))
            throw new WorkflowException("The examination can no longer be edited because it is " + Status + ".");

        CheckRange("Systolic blood pressure", d.BloodPressureSystolic, 40, 300);
        CheckRange("Diastolic blood pressure", d.BloodPressureDiastolic, 20, 200);
        CheckRange("Heart rate", d.HeartRate, 20, 300);
        CheckRange("Respiratory rate", d.RespiratoryRate, 4, 80);
        CheckRange("Oxygen saturation", d.OxygenSaturation, 50, 100);
        CheckRange("Temperature (°C)", d.TemperatureCelsius, 30m, 45m);
        CheckRange("Weight (kg)", d.WeightKg, 0.3m, 500m);
        CheckRange("Height (cm)", d.HeightCm, 20m, 260m);
        if (d.BloodPressureSystolic.HasValue && d.BloodPressureDiastolic.HasValue
            && d.BloodPressureDiastolic >= d.BloodPressureSystolic)
            throw new ExaminationValidationException("Diastolic pressure must be lower than systolic pressure.");

        ChiefComplaint = Clean(d.ChiefComplaint, 1000);
        HistoryOfPresentIllness = Clean(d.HistoryOfPresentIllness, 4000);
        BloodPressureSystolic = d.BloodPressureSystolic;
        BloodPressureDiastolic = d.BloodPressureDiastolic;
        HeartRate = d.HeartRate;
        RespiratoryRate = d.RespiratoryRate;
        TemperatureCelsius = d.TemperatureCelsius;
        OxygenSaturation = d.OxygenSaturation;
        WeightKg = d.WeightKg;
        HeightCm = d.HeightCm;
        PhysicalFindings = Clean(d.PhysicalFindings, 4000);
        Diagnosis = Clean(d.Diagnosis, 2000);
        TreatmentPlan = Clean(d.TreatmentPlan, 4000);
        FinalSuggestion = Clean(d.FinalSuggestion, 4000);
        RevisitRequired = d.RevisitRequired;
        RevisitDate = d.RevisitRequired ? d.RevisitDate : null;
        FollowUpNotes = Clean(d.FollowUpNotes, 2000);
        UpdatedAtUtc = now;
    }

    /// <summary>
    /// The doctor hands the examination to QA. The essentials must be filled in first. The end time and the
    /// duration (how long the examination took) are fixed at this moment.
    /// </summary>
    public void Submit(Actor doctor, DateTime now)
    {
        Require(ExaminationStatus.SubmittedForQa);

        var missing = new List<string>();
        if (string.IsNullOrWhiteSpace(ChiefComplaint)) missing.Add("chief complaint");
        if (string.IsNullOrWhiteSpace(PhysicalFindings)) missing.Add("examination findings");
        if (string.IsNullOrWhiteSpace(Diagnosis)) missing.Add("diagnosis");
        if (string.IsNullOrWhiteSpace(FinalSuggestion)) missing.Add("final suggestion");
        if (RevisitRequired && !RevisitDate.HasValue) missing.Add("revisit date");
        if (missing.Count > 0)
            throw new ExaminationValidationException("Please complete: " + string.Join(", ", missing) + ".");

        EndedAtUtc = now;
        DurationMinutes = Math.Max(1, (int)Math.Ceiling((now - StartedAtUtc).TotalMinutes));
        MoveTo(ExaminationStatus.SubmittedForQa, doctor, Status == ExaminationStatus.QaReturned ? "Resubmitted after QA feedback" : "Submitted for QA review", now);
    }

    // ---- QA: cross-check ---------------------------------------------------------------------------------

    /// <summary>
    /// QA confirms the examination is correct and complete (all four checks ticked). This is the "final
    /// submission": the examination now waits for payment. QA also confirms the amount to charge: the fee on the
    /// appointment was typed by the booking browser and is not verified anywhere else, so QA is the control that
    /// stops a wrong (for example zero) fee from reaching payment.
    /// </summary>
    public void QaApprove(Actor reviewer, bool complaint, bool vitals, bool diagnosis, bool plan, string? comments, decimal? confirmedAmountDue, DateTime now)
    {
        Require(ExaminationStatus.PaymentPending);
        if (!(complaint && vitals && diagnosis && plan))
            throw new WorkflowException("Every QA checklist item must be confirmed before approval. Return the examination to the doctor if something is wrong.");
        if (confirmedAmountDue.HasValue)
        {
            if (confirmedAmountDue.Value < 0 || confirmedAmountDue.Value > 1000000m)
                throw new ExaminationValidationException("The amount due must be between 0 and 1,000,000.");
            AmountDue = confirmedAmountDue.Value;
        }

        StampReview(reviewer, complaint, vitals, diagnosis, plan, comments, now);
        MoveTo(ExaminationStatus.PaymentPending, reviewer, "QA approved - awaiting payment", now);
    }

    /// <summary>QA sends the examination back to the doctor. A comment explaining what to fix is mandatory.</summary>
    public void QaReturn(Actor reviewer, string? comments, DateTime now)
    {
        Require(ExaminationStatus.QaReturned);
        if (string.IsNullOrWhiteSpace(comments))
            throw new ExaminationValidationException("Tell the doctor what needs to be corrected.");

        StampReview(reviewer, false, false, false, false, comments, now);
        MoveTo(ExaminationStatus.QaReturned, reviewer, "Returned to doctor: " + comments!.Trim(), now);
    }

    // ---- Payment and final report ------------------------------------------------------------------------

    /// <summary>
    /// Records the patient's payment. Once payment is complete the examination is finalised and the final report
    /// (with its report number) becomes available to the patient.
    /// </summary>
    public void RecordPayment(Actor cashier, decimal amount, string method, string? reference, DateTime now)
    {
        Require(ExaminationStatus.Finalized);

        var matched = PaymentMethods.FirstOrDefault(m => string.Equals(m, method?.Trim(), StringComparison.OrdinalIgnoreCase));
        if (matched is null)
            throw new ExaminationValidationException("Payment method must be one of: " + string.Join(", ", PaymentMethods) + ".");
        if (amount < AmountDue)
            throw new ExaminationValidationException("The amount paid (" + amount.ToString("0.00") + ") is less than the amount due (" + AmountDue.ToString("0.00") + ").");
        if (matched != "Cash" && string.IsNullOrWhiteSpace(reference))
            throw new ExaminationValidationException("A payment reference (transaction / receipt number) is required for " + matched + " payments.");

        AmountPaid = amount;
        PaymentMethod = matched;
        PaymentReference = Clean(reference, 100);
        PaidAtUtc = now;
        PaymentRecordedBy = cashier.Name;
        FinalizedAtUtc = now;
        ReportNumber = "EXM-" + now.ToString("yyyyMM") + "-" + Id.ToString("N")[..6].ToUpperInvariant();
        MoveTo(ExaminationStatus.Finalized, cashier, "Payment received (" + matched + ") - final report generated", now);
    }

    // ---- helpers -----------------------------------------------------------------------------------------

    private void StampReview(Actor reviewer, bool c, bool v, bool d, bool p, string? comments, DateTime now)
    {
        QaReviewerId = reviewer.Id;
        QaReviewerName = reviewer.Name;
        QaReviewedAtUtc = now;
        QaComments = Clean(comments, 2000);
        QaComplaintVerified = c;
        QaVitalsVerified = v;
        QaDiagnosisVerified = d;
        QaPlanVerified = p;
    }

    private void Require(ExaminationStatus target)
    {
        if (!ExaminationWorkflow.CanMove(Status, target))
            throw new WorkflowException("This action is not allowed while the examination is " + Status + ".");
    }

    private void MoveTo(ExaminationStatus target, Actor actor, string note, DateTime now)
    {
        History.Add(new ExaminationStatusLog(Id, Status, target, actor, note, now));
        Status = target;
        UpdatedAtUtc = now;
    }

    private static string? Clean(string? value, int max)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var v = value.Trim();
        return v.Length > max ? v[..max] : v;
    }

    private static void CheckRange(string label, int? value, int min, int max)
    {
        if (value.HasValue && (value < min || value > max))
                throw new ExaminationValidationException(label + " must be between " + min + " and " + max + ".");
    }

    private static void CheckRange(string label, decimal? value, decimal min, decimal max)
    {
        if (value.HasValue && (value < min || value > max))
            throw new ExaminationValidationException(label + " must be between " + min + " and " + max + ".");
    }
}
