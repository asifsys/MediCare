using Microsoft.EntityFrameworkCore;
using Payment.Api.Domain;

namespace Payment.Api.Infrastructure.Repositories;

/// <summary>
/// Write side: loads and stores invoices (with their payments) through EF Core.
/// </summary>
public sealed class InvoiceRepository : IInvoiceRepository
{
    private readonly PaymentDbContext _db;
    public InvoiceRepository(PaymentDbContext db)
    {
        _db = db;
    }

    public Task<InvoiceRecord?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return _db.Invoices.Include(i => i.Payments).FirstOrDefaultAsync(i => i.Id == id, ct);
    }

    public Task<InvoiceRecord?> GetByAppointmentAsync(Guid appointmentId, CancellationToken ct = default)
    {
        return _db.Invoices.Include(i => i.Payments)
            .FirstOrDefaultAsync(i => i.AppointmentId == appointmentId, ct);
    }

    public async Task AddAsync(InvoiceRecord invoice, CancellationToken ct = default)
    {
        await _db.Invoices.AddAsync(invoice, ct);
    }

    public void Update(InvoiceRecord invoice)
    {
        _db.Invoices.Update(invoice);
    }
}