using Payment.Api.Domain;

namespace Payment.Api.Infrastructure.Repositories;

/// <summary>
/// Contract for loading and saving payments. It can find a payment by idempotency key or gateway reference
/// but not by its own id.
/// </summary>
public interface IPaymentRepository
{
    Task<PaymentRecord?> GetByIdempotencyKeyAsync(string key, CancellationToken ct = default);
    Task<PaymentRecord?> GetByGatewayRefAsync(string gatewayRef, CancellationToken ct = default);
    Task AddAsync(PaymentRecord payment, CancellationToken ct = default);
    void Update(PaymentRecord payment);
}