using Examination.Api.Domain;

namespace Examination.Api.Reporting;

/// <summary>One doctor's totals for a month.</summary>
public sealed record DoctorMonthRow(
    Guid DoctorId, string DoctorName, int Total, int Finalized, int InReview, int Draft, int AwaitingPayment,
    int Physical, int Virtual, double AverageMinutes, decimal Revenue);

/// <summary>One examination in the detail listing / Excel "Examinations" sheet.</summary>
public sealed record ExaminationLine(
    string? ReportNumber, string DoctorName, string PatientName, string Mode, string Status,
    DateTime StartedLocal, int? DurationMinutes, string? Diagnosis, string? RevisitDate, decimal? AmountPaid, string? PaymentMethod);

public sealed record DoctorMonthlyReport(
    int Year, int Month, int UtcOffsetMinutes, DateTime GeneratedAtUtc,
    IReadOnlyList<DoctorMonthRow> Doctors, IReadOnlyList<ExaminationLine> Lines)
{
    /// <summary>
    /// First and last instant (UTC) of a calendar month as seen by a user whose clock is
    /// <paramref name="utcOffsetMinutes"/> ahead of UTC (India = 330). Without this an examination at 01:00 IST on
    /// the 1st would be counted in the previous month.
    /// </summary>
    public static (DateTime FromUtc, DateTime ToUtc) MonthRange(int year, int month, int utcOffsetMinutes)
    {
        var localStart = new DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Unspecified);
        var fromUtc = DateTime.SpecifyKind(localStart.AddMinutes(-utcOffsetMinutes), DateTimeKind.Utc);
        var toUtc = DateTime.SpecifyKind(localStart.AddMonths(1).AddMinutes(-utcOffsetMinutes), DateTimeKind.Utc);
        return (fromUtc, toUtc);
    }

    /// <summary>Groups the month's examinations by doctor. Done in memory: a month has at most a few thousand rows.</summary>
    public static DoctorMonthlyReport Build(int year, int month, int utcOffsetMinutes, IReadOnlyList<ExaminationRecord> rows, DateTime now)
    {
        var doctors = rows
            .GroupBy(r => new { r.DoctorId, r.DoctorName })
            .Select(g =>
            {
                var timed = g.Where(x => x.DurationMinutes.HasValue).Select(x => x.DurationMinutes!.Value).ToList();
                return new DoctorMonthRow(
                    g.Key.DoctorId,
                    g.Key.DoctorName,
                    g.Count(),
                    g.Count(x => x.Status == ExaminationStatus.Finalized),
                    g.Count(x => x.Status == ExaminationStatus.SubmittedForQa || x.Status == ExaminationStatus.QaReturned),
                    g.Count(x => x.Status == ExaminationStatus.Draft),
                    g.Count(x => x.Status == ExaminationStatus.PaymentPending),
                    g.Count(x => x.Mode == ExaminationMode.Physical),
                    g.Count(x => x.Mode == ExaminationMode.Virtual),
                    timed.Count == 0 ? 0 : Math.Round(timed.Average(), 1),
                    g.Where(x => x.Status == ExaminationStatus.Finalized).Sum(x => x.AmountPaid ?? 0m));
            })
            .OrderByDescending(d => d.Total)
            .ThenBy(d => d.DoctorName)
            .ToList();

        var lines = rows
            .OrderBy(r => r.StartedAtUtc)
            .Select(r => new ExaminationLine(
                r.ReportNumber, r.DoctorName, r.PatientName, r.Mode.ToString(), r.Status.ToString(),
                r.StartedAtUtc.AddMinutes(utcOffsetMinutes), r.DurationMinutes, r.Diagnosis,
                r.RevisitRequired && r.RevisitDate.HasValue ? r.RevisitDate.Value.ToString("yyyy-MM-dd") : null,
                r.AmountPaid, r.PaymentMethod))
            .ToList();

        return new DoctorMonthlyReport(year, month, utcOffsetMinutes, now, doctors, lines);
    }
}
