using MediatR;
using MediCare.Common.Exceptions;
using MediCare.Common.Time;
using Payment.Api.Domain;
using Payment.Api.Infrastructure.Gateways;
using Payment.Api.Infrastructure.Repositories;

namespace Payment.Api.Features.ProcessPayment;

/// <summary>
/// Starts a payment: replays an earlier result for a repeated idempotency key, checks the invoice can still
/// be paid, asks the gateway to create a payment intent and records the attempt as Pending.
/// </summary>
public sealed class ProcessPaymentHandler : IRequestHandler<ProcessPaymentCommand, ProcessPaymentResult>
{
    private readonly IInvoiceRepository _invoices;
    private readonly IPaymentRepository _payments;
    private readonly IPaymentGateway _gateway;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;

    public ProcessPaymentHandler(
        IInvoiceRepository invoices, IPaymentRepository payments,
        IPaymentGateway gateway, IUnitOfWork uow, IClock clock)
    {
        (_invoices, _payments, _gateway, _uow, _clock)
            = (invoices, payments, gateway, uow, clock);
    }

    public async Task<ProcessPaymentResult> Handle(
        ProcessPaymentCommand cmd, CancellationToken ct)
    {
        // Idempotency: return cached result if key was used before
        // Same key as before means a retry: return the earlier result instead of charging again. The client
        // secret is not stored, so it is returned empty.
        var existing = await _payments.GetByIdempotencyKeyAsync(cmd.IdempotencyKey, ct);
        if (existing is not null)
            return new ProcessPaymentResult(
                existing.Id, existing.GatewayRef, "", existing.Status.ToString());

        var invoice = await _invoices.GetByIdAsync(cmd.InvoiceId, ct)
            ?? throw new NotFoundException("Invoice", cmd.InvoiceId);

        // Do not let someone pay an invoice that is already settled.
        if (invoice.Status == InvoiceStatus.Paid)
            throw new ConflictException("Invoice is already paid.");
        if (invoice.Status == InvoiceStatus.Void)
            throw new DomainException("Cannot pay a voided invoice.");

        // Ask Stripe to prepare the payment. The amount comes from the stored invoice, never from the client,
        // so it cannot be tampered with.
        var intent = await _gateway.CreateIntentAsync(
            invoice.Total, invoice.Currency, cmd.IdempotencyKey,
            new Dictionary<string, string>
            {
                ["invoiceId"] = invoice.Id.ToString(),
                ["appointmentId"] = invoice.AppointmentId.ToString()
            }, ct);

        // Record the attempt as Pending. It only becomes Succeeded when Stripe's webhook confirms it.
        var payment = PaymentRecord.Create(
            invoice.Id, _gateway.Name, intent.GatewayRef,
            invoice.Total, invoice.Currency, cmd.IdempotencyKey, _clock);

        await _payments.AddAsync(payment, ct);
        await _uow.SaveChangesAsync(ct);

        return new ProcessPaymentResult(
            payment.Id, payment.GatewayRef, intent.ClientSecret, payment.Status.ToString());
    }
}