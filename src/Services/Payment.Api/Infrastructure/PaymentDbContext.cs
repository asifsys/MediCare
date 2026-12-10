using MassTransit;
using Microsoft.EntityFrameworkCore;
using Payment.Api.Domain;

namespace Payment.Api.Infrastructure;

/// <summary>
/// EF Core context for the Payment database (each service owns its own). It also hosts MassTransit's outbox
/// tables so messages are saved in the same transaction as the data change.
/// </summary>
public class PaymentDbContext : DbContext
{
    public DbSet<InvoiceRecord> Invoices
    {
        get
        {
            return Set<InvoiceRecord>();
        }
    }
    public DbSet<PaymentRecord> Payments
    {
        get
        {
            return Set<PaymentRecord>();
        }
    }

    public PaymentDbContext(DbContextOptions<PaymentDbContext> opts) : base(opts) { }

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.ApplyConfigurationsFromAssembly(typeof(PaymentDbContext).Assembly);
        // MassTransit's outbox tables live in this same database so a published message is saved in the same
        // transaction as the data change.
        mb.AddInboxStateEntity();
        mb.AddOutboxMessageEntity();
        mb.AddOutboxStateEntity();
        base.OnModelCreating(mb);
    }
}