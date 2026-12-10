using MediCare.Common.Exceptions;
using MediCare.Common.Time;
using MediCare.SharedKernel;
using Stripe;

namespace Payment.Api.Domain;

/// <summary>
/// Life cycle of an invoice: Draft, Issued (awaiting payment), Paid, Refunded or Void.
/// </summary>
public enum InvoiceStatus { Draft = 0, Issued = 1, Paid = 2, Refunded = 3, Void = 4 }

/// <summary>
/// Aggregate root for a bill raised for one appointment. It guards the legal status changes (a paid invoice
/// cannot be voided, only a paid one can be refunded) so money state cannot become inconsistent.
/// </summary>
public class InvoiceRecord : AggregateRoot
{
    public string InvoiceNo { get; private set; } = default!;
    public Guid AppointmentId { get; private set; }
    public Guid PatientId { get; private set; }
    public decimal Amount { get; private set; }
    public decimal Tax { get; private set; }
    public decimal Total { get; private set; }
    public string Currency { get; private set; } = "usd";
    public InvoiceStatus Status { get; private set; } = InvoiceStatus.Draft;
    public DateTime IssuedAt { get; private set; }
    public DateTime? DueAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private readonly List<PaymentRecord> _payments = [];
    public IReadOnlyList<PaymentRecord> Payments
    {
        get
        {
            return [.. _payments];
        }
    }

    private InvoiceRecord() { }

    /// <summary>
    /// Creates an issued invoice. The amount must be positive, the total is amount plus tax and the currency
    /// is stored lower-case to match Stripe.
    /// </summary>
    public static InvoiceRecord Create(
        Guid appointmentId, Guid patientId, decimal amount, decimal tax,
        string currency, DateTime? dueAt, IClock clock)
    {
        // An invoice must be for a positive amount.
        if (amount <= 0) throw new DomainException("Amount must be positive.");
        if (tax < 0) throw new DomainException("Tax cannot be negative.");

        return new InvoiceRecord
        {
            InvoiceNo = $"INV-{clock.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}",
            AppointmentId = appointmentId,
            PatientId = patientId,
            Amount = amount,
            Tax = tax,
            // Total is stored, not recomputed later, so a past invoice never changes if tax rules change.
            Total = amount + tax,
            Currency = currency.ToLowerInvariant(),
            Status = InvoiceStatus.Issued,
            IssuedAt = clock.UtcNow,
            DueAt = dueAt,
            CreatedAt = clock.UtcNow,
            UpdatedAt = clock.UtcNow
        };
    }

    /// <summary>
    /// Marks the invoice paid. Doing it twice is harmless (webhooks can repeat), and a voided invoice cannot
    /// be paid.
    /// </summary>
    public void MarkPaid(Guid paymentId, IClock clock)
    {
        // Idempotent: Stripe can deliver the same webhook more than once.
        if (Status == InvoiceStatus.Paid) return;
        if (Status == InvoiceStatus.Void) throw new DomainException("Cannot pay a voided invoice.");
        Status = InvoiceStatus.Paid;
        UpdatedAt = clock.UtcNow;
    }

    /// <summary>
    /// Marks a paid invoice as refunded; any other status is rejected.
    /// </summary>
    public void MarkRefunded(IClock clock)
    {
        if (Status != InvoiceStatus.Paid) throw new DomainException("Only paid invoices can be refunded.");
        Status = InvoiceStatus.Refunded;
        UpdatedAt = clock.UtcNow;
    }

    /// <summary>
    /// Cancels an unpaid invoice. A paid invoice must be refunded instead.
    /// </summary>
    public void Void(IClock clock)
    {
        if (Status == InvoiceStatus.Paid) throw new DomainException("Cannot void a paid invoice.");
        Status = InvoiceStatus.Void;
        UpdatedAt = clock.UtcNow;
    }
}