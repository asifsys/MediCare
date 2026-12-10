using ClosedXML.Excel;

namespace Examination.Api.Reporting;

/// <summary>Builds the monthly doctor workbook (.xlsx) with ClosedXML.</summary>
public static class ExcelReportBuilder
{
    public static byte[] Build(DoctorMonthlyReport report)
    {
        using var workbook = new XLWorkbook();
        var monthName = new DateTime(report.Year, report.Month, 1).ToString("MMMM yyyy");

        // ---- Sheet 1: one row per doctor --------------------------------------------------------------
        var summary = workbook.Worksheets.Add("Doctor Summary");
        summary.Cell(1, 1).Value = "MediCare - examinations per doctor, " + monthName;
        summary.Cell(1, 1).Style.Font.Bold = true;
        summary.Cell(1, 1).Style.Font.FontSize = 14;
        summary.Cell(2, 1).Value = "Generated " + report.GeneratedAtUtc.AddMinutes(report.UtcOffsetMinutes).ToString("yyyy-MM-dd HH:mm");

        string[] headers =
        {
            "Doctor", "Total examinations", "Finalized", "In QA review", "Draft", "Awaiting payment",
            "Physical", "Virtual", "Avg minutes", "Revenue (finalized)"
        };
        for (var c = 0; c < headers.Length; c++) summary.Cell(4, c + 1).Value = headers[c];
        StyleHeader(summary.Range(4, 1, 4, headers.Length));

        var row = 5;
        foreach (var d in report.Doctors)
        {
            summary.Cell(row, 1).Value = d.DoctorName;
            summary.Cell(row, 2).Value = d.Total;
            summary.Cell(row, 3).Value = d.Finalized;
            summary.Cell(row, 4).Value = d.InReview;
            summary.Cell(row, 5).Value = d.Draft;
            summary.Cell(row, 6).Value = d.AwaitingPayment;
            summary.Cell(row, 7).Value = d.Physical;
            summary.Cell(row, 8).Value = d.Virtual;
            summary.Cell(row, 9).Value = d.AverageMinutes;
            summary.Cell(row, 10).Value = d.Revenue;
            summary.Cell(row, 10).Style.NumberFormat.Format = "#,##0.00";
            row++;
        }

        // Totals row (SUM formulas so the sheet stays correct if someone edits a cell).
        if (report.Doctors.Count > 0)
        {
            summary.Cell(row, 1).Value = "TOTAL";
            for (var col = 2; col <= 8; col++)
                summary.Cell(row, col).FormulaA1 = "SUM(" + summary.Cell(5, col).Address + ":" + summary.Cell(row - 1, col).Address + ")";
            summary.Cell(row, 10).FormulaA1 = "SUM(" + summary.Cell(5, 10).Address + ":" + summary.Cell(row - 1, 10).Address + ")";
            summary.Cell(row, 10).Style.NumberFormat.Format = "#,##0.00";
            summary.Range(row, 1, row, headers.Length).Style.Font.Bold = true;
        }
        else
        {
            summary.Cell(5, 1).Value = "No examinations in this month.";
        }
        summary.Columns().AdjustToContents();

        // ---- Sheet 2: every examination ----------------------------------------------------------------
        var detail = workbook.Worksheets.Add("Examinations");
        string[] detailHeaders =
        {
            "Report no.", "Doctor", "Patient", "Mode", "Status", "Started", "Minutes", "Diagnosis", "Revisit date", "Amount paid", "Payment method"
        };
        for (var c = 0; c < detailHeaders.Length; c++) detail.Cell(1, c + 1).Value = detailHeaders[c];
        StyleHeader(detail.Range(1, 1, 1, detailHeaders.Length));

        var r = 2;
        foreach (var l in report.Lines)
        {
            detail.Cell(r, 1).Value = l.ReportNumber ?? "";
            detail.Cell(r, 2).Value = l.DoctorName;
            detail.Cell(r, 3).Value = l.PatientName;
            detail.Cell(r, 4).Value = l.Mode;
            detail.Cell(r, 5).Value = l.Status;
            detail.Cell(r, 6).Value = l.StartedLocal;
            detail.Cell(r, 6).Style.DateFormat.Format = "yyyy-MM-dd HH:mm";
            detail.Cell(r, 7).Value = l.DurationMinutes ?? 0;
            detail.Cell(r, 8).Value = l.Diagnosis ?? "";
            detail.Cell(r, 9).Value = l.RevisitDate ?? "";
            detail.Cell(r, 10).Value = l.AmountPaid ?? 0m;
            detail.Cell(r, 10).Style.NumberFormat.Format = "#,##0.00";
            detail.Cell(r, 11).Value = l.PaymentMethod ?? "";
            r++;
        }
        detail.SheetView.FreezeRows(1);
        detail.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static void StyleHeader(IXLRange range)
    {
        range.Style.Font.Bold = true;
        range.Style.Fill.BackgroundColor = XLColor.LightSteelBlue;
        range.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
    }
}
