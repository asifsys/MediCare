using Payment.Api.Domain;

namespace Payment.Api.Features.Shared;

/// <summary>
/// One page of results plus the total count, so the UI can build pagination without a second request.
/// </summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int Size);

/// <summary>
/// Slim invoice row for lists.
/// </summary>
public sealed class InvoiceListItemDto
{
    public Guid Id { get; init; }
    public string InvoiceNo { get; init; } = default!;
    public Guid AppointmentId { get; init; }
    public Guid PatientId { get; init; }
    public decimal Amount { get; init; }
    public decimal Tax { get; init; }
    public decimal Total { get; init; }
    public string Currency { get; init; } = default!;
    public InvoiceStatus Status { get; init; }
    public DateTime IssuedAt { get; init; }
    public DateTime? DueAt { get; init; }
    public DateTime CreatedAt { get; init; }
}

/// <summary>
/// Full invoice including its payment attempts. DTOs separate what the API returns from the domain model, so
/// internal changes do not break clients.
/// </summary>
public sealed class InvoiceDetailDto
{
    public Guid Id { get; init; }
    public string InvoiceNo { get; init; } = default!;
    public Guid AppointmentId { get; init; }
    public Guid PatientId { get; init; }
    public decimal Amount { get; init; }
    public decimal Tax { get; init; }
    public decimal Total { get; init; }
    public string Currency { get; init; } = default!;
    public InvoiceStatus Status { get; init; }
    public DateTime IssuedAt { get; init; }
    public DateTime? DueAt { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }
    public List<PaymentDto> Payments { get; set; } = [];
}

/// <summary>
/// One payment attempt as shown to clients.
/// </summary>
public sealed record PaymentDto(
    Guid Id, string Gateway, string GatewayRef, decimal Amount,
    string Currency, PaymentStatus Status, DateTime? ProcessedAt, string? FailureReason);