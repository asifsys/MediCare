using Examination.Api.Domain;

namespace Examination.Api.Contracts;

public sealed record StartExaminationRequest(Guid AppointmentId);

public sealed record QaApproveRequest(
    bool ComplaintVerified, bool VitalsVerified, bool DiagnosisVerified, bool PlanVerified, string? Comments, decimal? AmountDue = null);

public sealed record QaReturnRequest(string? Comments);

public sealed record PaymentRequest(decimal Amount, string Method, string? Reference);

/// <summary>
/// A bill is created when QA approves an examination (the patient now owes the fee) and is Paid when the payment
/// is recorded. There is no separate bills table: a bill is a view of the examination, so the amount, the payment
/// and the final report can never disagree.
/// </summary>
public sealed record BillDto(
    Guid ExaminationId, string BillNumber, string? ReportNumber, string PatientName, string DoctorName, string Mode,
    string Status, decimal AmountDue, decimal? AmountPaid, DateTime IssuedAtUtc, DateTime? PaidAtUtc,
    string? PaymentMethod, string? PaymentReference)
{
    public static string NumberFor(ExaminationRecord e)
    {
        return "BILL-" + (e.QaReviewedAtUtc ?? e.StartedAtUtc).ToString("yyyyMM") + "-" + e.Id.ToString("N")[..6].ToUpperInvariant();
    }

    public static BillDto From(ExaminationRecord e)
    {
        return new BillDto(
            e.Id, NumberFor(e), e.ReportNumber, e.PatientName, e.DoctorName, e.Mode.ToString(),
            e.Status == ExaminationStatus.Finalized ? "Paid" : "Issued",
            e.AmountDue, e.AmountPaid, e.QaReviewedAtUtc ?? e.StartedAtUtc, e.PaidAtUtc, e.PaymentMethod, e.PaymentReference);
    }
}

public sealed record StatusLogDto(
    string? From, string To, string ActorName, string ActorRole, string? Note, DateTime AtUtc);

/// <summary>One row of a list: enough to show a table and decide which button to offer.</summary>
public sealed record ExaminationSummaryDto(
    Guid Id, string? ReportNumber, Guid AppointmentId, string PatientName, string DoctorName,
    string Mode, string Status, DateTime StartedAtUtc, DateTime? EndedAtUtc, int? DurationMinutes,
    string? Diagnosis, decimal AmountDue, DateTime? FinalizedAtUtc)
{
    public static ExaminationSummaryDto From(ExaminationRecord e, bool includeClinical)
    {
        return new ExaminationSummaryDto(
            e.Id, e.ReportNumber, e.AppointmentId, e.PatientName, e.DoctorName,
            e.Mode.ToString(), e.Status.ToString(), e.StartedAtUtc, e.EndedAtUtc, e.DurationMinutes,
            includeClinical ? e.Diagnosis : null, e.AmountDue, e.FinalizedAtUtc);
    }
}

/// <summary>
/// Full examination. When <c>clinicalHidden</c> is true (a patient looking at an examination that is not final
/// yet) the clinical fields are blanked, so a patient never sees a draft or a note still under QA review.
/// </summary>
public sealed class ExaminationDto
{
    public Guid Id { get; init; }
    public string? ReportNumber { get; init; }
    public Guid AppointmentId { get; init; }
    public Guid PatientId { get; init; }
    public string PatientName { get; init; } = "";
    public Guid DoctorId { get; init; }
    public string DoctorName { get; init; } = "";
    public string Mode { get; init; } = "";
    public string Status { get; init; } = "";
    public DateTime AppointmentScheduledAtUtc { get; init; }
    public DateTime StartedAtUtc { get; init; }
    public DateTime? EndedAtUtc { get; init; }
    public int? DurationMinutes { get; init; }
    public bool ClinicalHidden { get; init; }

    public ClinicalData? Clinical { get; init; }

    public string? QaReviewerName { get; init; }
    public DateTime? QaReviewedAtUtc { get; init; }
    public string? QaComments { get; init; }
    public bool QaComplaintVerified { get; init; }
    public bool QaVitalsVerified { get; init; }
    public bool QaDiagnosisVerified { get; init; }
    public bool QaPlanVerified { get; init; }

    public decimal AmountDue { get; init; }
    public decimal? AmountPaid { get; init; }
    public string? PaymentMethod { get; init; }
    public string? PaymentReference { get; init; }
    public DateTime? PaidAtUtc { get; init; }
    public string? PaymentRecordedBy { get; init; }
    public DateTime? FinalizedAtUtc { get; init; }

    public List<StatusLogDto> History { get; init; } = new();

    public static ExaminationDto From(ExaminationRecord e, bool includeClinical)
    {
        return new ExaminationDto
        {
            Id = e.Id,
            ReportNumber = e.ReportNumber,
            AppointmentId = e.AppointmentId,
            PatientId = e.PatientId,
            PatientName = e.PatientName,
            DoctorId = e.DoctorId,
            DoctorName = e.DoctorName,
            Mode = e.Mode.ToString(),
            Status = e.Status.ToString(),
            AppointmentScheduledAtUtc = e.AppointmentScheduledAtUtc,
            StartedAtUtc = e.StartedAtUtc,
            EndedAtUtc = e.EndedAtUtc,
            DurationMinutes = e.DurationMinutes,
            ClinicalHidden = !includeClinical,
            Clinical = includeClinical ? ClinicalOf(e) : null,
            QaReviewerName = includeClinical ? e.QaReviewerName : null,
            QaReviewedAtUtc = includeClinical ? e.QaReviewedAtUtc : null,
            QaComments = includeClinical ? e.QaComments : null,
            QaComplaintVerified = e.QaComplaintVerified,
            QaVitalsVerified = e.QaVitalsVerified,
            QaDiagnosisVerified = e.QaDiagnosisVerified,
            QaPlanVerified = e.QaPlanVerified,
            AmountDue = e.AmountDue,
            AmountPaid = e.AmountPaid,
            PaymentMethod = e.PaymentMethod,
            PaymentReference = e.PaymentReference,
            PaidAtUtc = e.PaidAtUtc,
            PaymentRecordedBy = e.PaymentRecordedBy,
            FinalizedAtUtc = e.FinalizedAtUtc,
            History = includeClinical
                ? e.History.OrderBy(h => h.AtUtc)
                    .Select(h => new StatusLogDto(h.FromStatus?.ToString(), h.ToStatus.ToString(), h.ActorName, h.ActorRole, h.Note, h.AtUtc))
                    .ToList()
                : new List<StatusLogDto>()
        };
    }

    private static ClinicalData ClinicalOf(ExaminationRecord e)
    {
        return new ClinicalData
        {
            ChiefComplaint = e.ChiefComplaint,
            HistoryOfPresentIllness = e.HistoryOfPresentIllness,
            BloodPressureSystolic = e.BloodPressureSystolic,
            BloodPressureDiastolic = e.BloodPressureDiastolic,
            HeartRate = e.HeartRate,
            RespiratoryRate = e.RespiratoryRate,
            TemperatureCelsius = e.TemperatureCelsius,
            OxygenSaturation = e.OxygenSaturation,
            WeightKg = e.WeightKg,
            HeightCm = e.HeightCm,
            PhysicalFindings = e.PhysicalFindings,
            Diagnosis = e.Diagnosis,
            TreatmentPlan = e.TreatmentPlan,
            FinalSuggestion = e.FinalSuggestion,
            RevisitRequired = e.RevisitRequired,
            RevisitDate = e.RevisitDate,
            FollowUpNotes = e.FollowUpNotes
        };
    }
}
