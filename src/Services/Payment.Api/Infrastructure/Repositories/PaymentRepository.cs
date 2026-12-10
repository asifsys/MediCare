using Microsoft.EntityFrameworkCore;
using Payment.Api.Domain;

namespace Payment.Api.Infrastructure.Repositories;

/// <summary>
/// Write side for payments, with lookups by idempotency key and by the gateway's reference.
/// </summary>
public sealed class PaymentRepository : IPaymentRepository
{
    private readonly PaymentDbContext _db;
    public PaymentRepository(PaymentDbContext db)
    {
        _db = db;
    }

    public Task<PaymentRecord?> GetByIdempotencyKeyAsync(string key, CancellationToken ct = default)
    {
        return _db.Payments.FirstOrDefaultAsync(p => p.IdempotencyKey == key, ct);
    }

    public Task<PaymentRecord?> GetByGatewayRefAsync(string gatewayRef, CancellationToken ct = default)
    {
        return _db.Payments.FirstOrDefaultAsync(p => p.GatewayRef == gatewayRef, ct);
    }

    public async Task AddAsync(PaymentRecord payment, CancellationToken ct = default)
    {
        await _db.Payments.AddAsync(payment, ct);
    }

    public void Update(PaymentRecord payment)
    {
        _db.Payments.Update(payment);
    }
}