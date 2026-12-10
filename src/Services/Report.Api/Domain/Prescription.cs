using MediCare.Common.Exceptions;
using MediCare.SharedKernel;

namespace Report.Api.Domain;

/// <summary>
/// One prescribed medicine on a report, with dosage, frequency and duration. It belongs to its report and is
/// created only through it.
/// </summary>
public class Prescription : Entity
{
    public Guid ReportId { get; private set; }
    public string Medicine { get; private set; } = default!;
    public string Dosage { get; private set; } = default!;
    public string Frequency { get; private set; } = default!;
    public string Duration { get; private set; } = default!;
    public string? Instructions { get; private set; }

    private Prescription() { }

    internal static Prescription Create(
        Guid reportId, string medicine, string dosage,
        string frequency, string duration, string? instructions)
    {
        if (string.IsNullOrWhiteSpace(medicine))
            throw new DomainException("Medicine is required.");
        if (string.IsNullOrWhiteSpace(dosage))
            throw new DomainException("Dosage is required.");

        return new Prescription
        {
            ReportId = reportId,
            Medicine = medicine.Trim(),
            Dosage = dosage.Trim(),
            Frequency = frequency.Trim(),
            Duration = duration.Trim(),
            Instructions = instructions?.Trim()
        };
    }
}