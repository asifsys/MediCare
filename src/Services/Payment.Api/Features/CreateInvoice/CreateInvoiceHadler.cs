using MediatR;
using MediCare.Common.Time;
using Microsoft.Extensions.Options;
using Payment.Api.Domain;
using Payment.Api.Infrastructure.Repositories;
using Payment.Api.Options;

namespace Payment.Api.Features.CreateInvoice;

/// <summary>
/// Creates the invoice for an appointment, once. If one already exists it is returned instead, so a repeated
/// message cannot bill a patient twice.
/// </summary>
public sealed class CreateInvoiceHandler : IRequestHandler<CreateInvoiceCommand, Guid>
{
    private readonly IInvoiceRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;
    private readonly StripeOptions _opts;

    public CreateInvoiceHandler(
        IInvoiceRepository repo, IUnitOfWork uow, IClock clock,
        IOptions<StripeOptions> opts)
    {
        (_repo, _uow, _clock, _opts) = (repo, uow, clock, opts.Value);
    }

    public async Task<Guid> Handle(CreateInvoiceCommand cmd, CancellationToken ct)
    {
        // Idempotent: if invoice for this appointment exists, return it
        // Message brokers may deliver a message more than once. One invoice per appointment keeps the handler
        // safe to repeat.
        var existing = await _repo.GetByAppointmentAsync(cmd.AppointmentId, ct);
        if (existing is not null) return existing.Id;

        var tax = Math.Round(cmd.Amount * 0.05m, 2);   // 5% tax — replace with real logic
        var invoice = InvoiceRecord.Create(
            cmd.AppointmentId, cmd.PatientId, cmd.Amount, tax,
            _opts.Currency, _clock.UtcNow.AddDays(7), _clock);

        await _repo.AddAsync(invoice, ct);
        await _uow.SaveChangesAsync(ct);
        return invoice.Id;
    }
}