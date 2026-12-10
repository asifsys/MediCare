
using MediCare.Common.Exceptions;
using MediCare.Common.Time;
using MediCare.SharedKernel;

namespace Payment.Api.Domain;

/// <summary>
/// Result of one payment attempt: Pending, Succeeded, Failed or Refunded.
/// </summary>
public enum PaymentStatus { Pending = 0, Succeeded = 1, Failed = 2, Refunded = 3 }

/// <summary>
/// One attempt to pay an invoice through a gateway. It stores the gateway's reference and the idempotency key
/// so the same attempt is never created or charged twice.
/// </summary>
public class PaymentRecord : AggregateRoot
{
    public Guid InvoiceId { get; private set; }
    public string Gateway { get; private set; } = default!;
    public string GatewayRef { get; private set; } = default!;
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = "usd";
    public PaymentStatus Status { get; private set; } = PaymentStatus.Pending;
    public string IdempotencyKey { get; private set; } = default!;
    public string? FailureReason { get; private set; }
    public DateTime? ProcessedAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private PaymentRecord() { }

    /// <summary>
    /// Creates a pending payment attempt. A gateway reference and a positive amount are required.
    /// </summary>
    public static PaymentRecord Create(
        Guid invoiceId, string gateway, string gatewayRef, decimal amount,
        string currency, string idempotencyKey, IClock clock)
    {
        if (string.IsNullOrWhiteSpace(gatewayRef))
            throw new DomainException("Gateway reference is required.");
        if (amount <= 0) throw new DomainException("Amount must be positive.");

        return new PaymentRecord
        {
            InvoiceId = invoiceId,
            Gateway = gateway,
            GatewayRef = gatewayRef,
            Amount = amount,
            Currency = currency.ToLowerInvariant(),
            // Stored so a repeated request with the same key returns the original payment instead of creating
            // another.
            IdempotencyKey = idempotencyKey,
            Status = PaymentStatus.Pending,
            CreatedAt = clock.UtcNow,
            UpdatedAt = clock.UtcNow
        };
    }

    /// <summary>
    /// Records that the gateway confirmed the payment.
    /// </summary>
    public void Succeed(IClock clock)
    {
        Status = PaymentStatus.Succeeded;
        ProcessedAt = clock.UtcNow;
        UpdatedAt = clock.UtcNow;
    }

    /// <summary>
    /// Records that the payment failed, with the reason.
    /// </summary>
    public void Fail(string reason, IClock clock)
    {
        Status = PaymentStatus.Failed;
        FailureReason = reason;
        ProcessedAt = clock.UtcNow;
        UpdatedAt = clock.UtcNow;
    }

    /// <summary>
    /// Records that the payment was refunded.
    /// </summary>
    public void MarkRefunded(IClock clock)
    {
        Status = PaymentStatus.Refunded;
        UpdatedAt = clock.UtcNow;
    }
}