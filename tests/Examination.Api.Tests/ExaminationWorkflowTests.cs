using Examination.Api.Contracts;
using Examination.Api.Domain;
using Examination.Api.Reporting;
using Xunit;

namespace Examination.Api.Tests;

/// <summary>
/// Unit tests for the examination business rules (no database, no HTTP). Run: dotnet test tests/Examination.Api.Tests
/// Each test names the rule it protects.
/// </summary>
public class ExaminationWorkflowTests
{
    private static readonly DateTime T0 = new(2026, 11, 4, 9, 0, 0, DateTimeKind.Utc);
    private static readonly Actor Doctor = new(Guid.NewGuid(), "Dr Who", "Doctor");
    private static readonly Actor Qa = new(Guid.NewGuid(), "Quinn QA", "QA");
    private static readonly Actor Cashier = new(Guid.NewGuid(), "Cass Cashier", "Admin");

    private static ExaminationRecord NewExam(ExaminationMode mode = ExaminationMode.Virtual, decimal fee = 40m) =>
        ExaminationRecord.Start(Guid.NewGuid(), Guid.NewGuid(), "Pat Ient", Doctor.Id, Doctor.Name, mode, T0, fee, T0);

    private static ClinicalData Complete() => new()
    {
        ChiefComplaint = "Cough",
        PhysicalFindings = "Clear chest",
        Diagnosis = "Bronchitis",
        FinalSuggestion = "Rest and fluids",
        BloodPressureSystolic = 120,
        BloodPressureDiastolic = 80
    };

    private static ExaminationRecord Submitted()
    {
        var e = NewExam();
        e.UpdateClinical(Complete(), T0.AddMinutes(5));
        e.Submit(Doctor, T0.AddMinutes(14));
        return e;
    }

    private static ExaminationRecord Approved()
    {
        var e = Submitted();
        e.QaApprove(Qa, true, true, true, true, "ok", null, T0.AddMinutes(30));
        return e;
    }

    [Fact]
    public void A_new_examination_is_a_draft_with_an_audit_entry_and_keeps_the_mode()
    {
        var e = NewExam(ExaminationMode.Physical);
        Assert.Equal(ExaminationStatus.Draft, e.Status);
        Assert.Equal(ExaminationMode.Physical, e.Mode);
        Assert.Equal(1, e.History.Count);
        Assert.Null(e.ReportNumber);
    }

    [Fact]
    public void Submit_requires_the_essential_fields_and_names_what_is_missing()
    {
        var e = NewExam();
        var ex = Assert.Throws<ExaminationValidationException>(() => e.Submit(Doctor, T0.AddMinutes(5)));
        Assert.Contains("chief complaint", ex.Message);
        Assert.Contains("diagnosis", ex.Message);
        Assert.Equal(ExaminationStatus.Draft, e.Status);
    }

    [Fact]
    public void Revisit_date_is_required_when_a_revisit_is_requested()
    {
        var e = NewExam();
        var data = Complete();
        data.RevisitRequired = true;
        e.UpdateClinical(data, T0);
        var ex = Assert.Throws<ExaminationValidationException>(() => e.Submit(Doctor, T0.AddMinutes(5)));
        Assert.Contains("revisit date", ex.Message);
    }

    [Fact]
    public void Submit_records_end_time_and_rounds_the_duration_up_to_whole_minutes()
    {
        var e = NewExam();
        e.UpdateClinical(Complete(), T0);
        e.Submit(Doctor, T0.AddMinutes(12).AddSeconds(5));
        Assert.Equal(ExaminationStatus.SubmittedForQa, e.Status);
        Assert.Equal(13, e.DurationMinutes);
    }

    [Fact]
    public void Duration_is_never_less_than_one_minute()
    {
        var e = NewExam();
        e.UpdateClinical(Complete(), T0);
        e.Submit(Doctor, T0.AddSeconds(10));
        Assert.Equal(1, e.DurationMinutes);
    }

    [Fact]
    public void A_submitted_examination_can_no_longer_be_edited_by_the_doctor()
    {
        var e = Submitted();
        Assert.Throws<WorkflowException>(() => e.UpdateClinical(Complete(), T0.AddMinutes(20)));
    }

    [Fact]
    public void Vital_signs_outside_plausible_ranges_are_rejected()
    {
        var e = NewExam();
        var bad = Complete();
        bad.OxygenSaturation = 140;
        Assert.Throws<ExaminationValidationException>(() => e.UpdateClinical(bad, T0));
        var badBp = Complete();
        badBp.BloodPressureSystolic = 80;
        badBp.BloodPressureDiastolic = 90;
        Assert.Throws<ExaminationValidationException>(() => e.UpdateClinical(badBp, T0));
    }

    [Fact]
    public void QA_must_confirm_every_checklist_item_to_approve()
    {
        var e = Submitted();
        Assert.Throws<WorkflowException>(() => e.QaApprove(Qa, true, true, false, true, null, null, T0.AddMinutes(20)));
        Assert.Equal(ExaminationStatus.SubmittedForQa, e.Status);
    }

    [Fact]
    public void QA_approval_moves_to_payment_and_can_correct_the_amount_due()
    {
        var e = Submitted();
        e.QaApprove(Qa, true, true, true, true, "all good", 55m, T0.AddMinutes(20));
        Assert.Equal(ExaminationStatus.PaymentPending, e.Status);
        Assert.Equal(55m, e.AmountDue);
        Assert.Equal("Quinn QA", e.QaReviewerName);
    }

    [Fact]
    public void A_negative_amount_due_is_rejected()
    {
        var e = Submitted();
        Assert.Throws<ExaminationValidationException>(() => e.QaApprove(Qa, true, true, true, true, null, -1m, T0.AddMinutes(20)));
    }

    [Fact]
    public void Returning_to_the_doctor_needs_a_comment_and_reopens_editing_and_resubmission()
    {
        var e = Submitted();
        Assert.Throws<ExaminationValidationException>(() => e.QaReturn(Qa, "  ", T0.AddMinutes(20)));
        e.QaReturn(Qa, "Diagnosis does not match findings", T0.AddMinutes(20));
        Assert.Equal(ExaminationStatus.QaReturned, e.Status);

        var fix = Complete();
        fix.Diagnosis = "Acute bronchitis";
        e.UpdateClinical(fix, T0.AddMinutes(25));
        e.Submit(Doctor, T0.AddMinutes(30));
        Assert.Equal(ExaminationStatus.SubmittedForQa, e.Status);
    }

    [Fact]
    public void Payment_cannot_be_recorded_before_QA_approval()
    {
        var e = Submitted();
        Assert.Throws<WorkflowException>(() => e.RecordPayment(Cashier, 40m, "Cash", null, T0.AddMinutes(25)));
    }

    [Fact]
    public void Payment_below_the_amount_due_or_with_an_unknown_method_is_rejected()
    {
        var e = Approved();
        Assert.Throws<ExaminationValidationException>(() => e.RecordPayment(Cashier, 39.99m, "Cash", null, T0.AddMinutes(40)));
        Assert.Throws<ExaminationValidationException>(() => e.RecordPayment(Cashier, 40m, "Bitcoin", null, T0.AddMinutes(40)));
        Assert.Equal(ExaminationStatus.PaymentPending, e.Status);
    }

    [Fact]
    public void Non_cash_payment_needs_a_reference()
    {
        var e = Approved();
        Assert.Throws<ExaminationValidationException>(() => e.RecordPayment(Cashier, 40m, "UPI", " ", T0.AddMinutes(40)));
        e.RecordPayment(Cashier, 40m, "UPI", "UPI-1", T0.AddMinutes(41));
        Assert.Equal(ExaminationStatus.Finalized, e.Status);
    }

    [Fact]
    public void Payment_finalises_the_examination_and_issues_a_report_number()
    {
        var e = Approved();
        e.RecordPayment(Cashier, 40m, "Cash", null, T0.AddMinutes(40));
        Assert.Equal(ExaminationStatus.Finalized, e.Status);
        Assert.NotNull(e.ReportNumber);
        Assert.True(e.ReportNumber!.StartsWith("EXM-202611-"));
        Assert.Equal(40m, e.AmountPaid);
        Assert.Equal("Cass Cashier", e.PaymentRecordedBy);
    }

    [Fact]
    public void A_final_examination_cannot_be_changed_or_paid_twice()
    {
        var e = Approved();
        e.RecordPayment(Cashier, 40m, "Cash", null, T0.AddMinutes(40));
        Assert.Throws<WorkflowException>(() => e.RecordPayment(Cashier, 40m, "Cash", null, T0.AddMinutes(41)));
        Assert.Throws<WorkflowException>(() => e.UpdateClinical(Complete(), T0.AddMinutes(41)));
        Assert.Throws<WorkflowException>(() => e.QaReturn(Qa, "late", T0.AddMinutes(41)));
    }

    [Fact]
    public void The_audit_trail_records_every_step_in_order()
    {
        var e = Approved();
        e.RecordPayment(Cashier, 40m, "Card", "TXN9", T0.AddMinutes(40));
        var steps = string.Join(">", e.History.OrderBy(h => h.AtUtc).Select(h => h.ToStatus));
        Assert.Equal("Draft>SubmittedForQa>PaymentPending>Finalized", steps);
    }

    [Fact]
    public void Workflow_table_allows_only_the_documented_moves()
    {
        Assert.True(ExaminationWorkflow.CanMove(ExaminationStatus.Draft, ExaminationStatus.SubmittedForQa));
        Assert.False(ExaminationWorkflow.CanMove(ExaminationStatus.Draft, ExaminationStatus.Finalized));
        Assert.False(ExaminationWorkflow.CanMove(ExaminationStatus.PaymentPending, ExaminationStatus.QaReturned));
        Assert.False(ExaminationWorkflow.CanMove(ExaminationStatus.Finalized, ExaminationStatus.Draft));
    }

    // ---- monthly doctor report ---------------------------------------------------------------------------

    [Fact]
    public void Month_range_respects_the_users_utc_offset()
    {
        // India (+05:30): 1 Nov 00:00 local is 31 Oct 18:30 UTC.
        var (from, to) = DoctorMonthlyReport.MonthRange(2026, 11, 330);
        Assert.Equal(new DateTime(2026, 10, 31, 18, 30, 0, DateTimeKind.Utc), from);
        Assert.Equal(new DateTime(2026, 11, 30, 18, 30, 0, DateTimeKind.Utc), to);
    }

    [Fact]
    public void Monthly_report_counts_per_doctor_by_mode_and_status_and_sums_revenue_of_final_exams_only()
    {
        var finalised = Approved();
        finalised.RecordPayment(Cashier, 40m, "Cash", null, T0.AddMinutes(40));
        var draft = NewExam(ExaminationMode.Physical);
        var other = ExaminationRecord.Start(Guid.NewGuid(), Guid.NewGuid(), "P2", Guid.NewGuid(), "Dr Other", ExaminationMode.Physical, T0, 10m, T0);

        var report = DoctorMonthlyReport.Build(2026, 11, 0, new[] { finalised, draft, other }, T0);

        var who = report.Doctors.Single(d => d.DoctorName == "Dr Who");
        Assert.Equal(2, who.Total);
        Assert.Equal(1, who.Finalized);
        Assert.Equal(1, who.Draft);
        Assert.Equal(1, who.Virtual);
        Assert.Equal(1, who.Physical);
        Assert.Equal(40m, who.Revenue);
        Assert.Equal(14d, who.AverageMinutes);   // only the submitted exam has a duration: 09:00 to 09:14
        Assert.Equal(2, report.Doctors.Count);
        Assert.Equal(3, report.Lines.Count);
        Assert.Equal("Dr Who", report.Doctors[0].DoctorName);   // most examinations first
    }

    // ---- bills -------------------------------------------------------------------------------------------

    [Fact]
    public void A_bill_exists_only_after_QA_approval_and_is_issued_then_paid()
    {
        var e = Submitted();
        var approvedAt = T0.AddMinutes(30);
        e.QaApprove(Qa, true, true, true, true, null, 55m, approvedAt);

        var issued = BillDto.From(e);
        Assert.Equal("Issued", issued.Status);
        Assert.Equal(55m, issued.AmountDue);
        Assert.Null(issued.PaidAtUtc);
        Assert.True(issued.BillNumber.StartsWith("BILL-202611-"));
        Assert.Equal(approvedAt, issued.IssuedAtUtc);

        e.RecordPayment(Cashier, 55m, "Card", "TXN-1", T0.AddMinutes(45));
        var paid = BillDto.From(e);
        Assert.Equal("Paid", paid.Status);
        Assert.Equal(55m, paid.AmountPaid);
        Assert.Equal(issued.BillNumber, paid.BillNumber);      // the number never changes between issue and payment
        Assert.Equal(e.ReportNumber, paid.ReportNumber);
    }
}

