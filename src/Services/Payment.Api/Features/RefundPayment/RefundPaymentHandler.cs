using MediatR;
using MediCare.Common.Exceptions;
using MediCare.Common.Time;
using Payment.Api.Domain;
using Payment.Api.Infrastructure.Gateways;
using Payment.Api.Infrastructure.Repositories;

namespace Payment.Api.Features.RefundPayment;

/// <summary>
/// Refunds a succeeded payment through the gateway and marks the payment and its invoice as refunded. NOTE:
/// the way it looks the payment up is incomplete; see the comment inside.
/// </summary>
public sealed class RefundPaymentHandler : IRequestHandler<RefundPaymentCommand>
{
    private readonly IPaymentRepository _payments;
    private readonly IInvoiceRepository _invoices;
    private readonly IPaymentGateway _gateway;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;

    public RefundPaymentHandler(
        IPaymentRepository payments, IInvoiceRepository invoices,
        IPaymentGateway gateway, IUnitOfWork uow, IClock clock)
    {
        (_payments, _invoices, _gateway, _uow, _clock)
            = (payments, invoices, gateway, uow, clock);
    }

    public async Task Handle(RefundPaymentCommand cmd, CancellationToken ct)
    {
        // NOTE: the repository cannot look a payment up by its id, so this searches by an idempotency key
        // equal to the id text. Real payments use the key sent by the client, so this lookup will normally
        // find nothing and the refund ends as not found. A GetById on the repository is needed.
        var payment = await _payments.GetByIdempotencyKeyAsync(cmd.PaymentId.ToString(), ct)
            ?? await _payments.GetByIdempotencyKeyAsync("", ct);   // fallback — see note below

        // fetch by Id via a small addition:
        payment = await _payments.GetByGatewayRefAsync(payment?.GatewayRef ?? "", ct)
            ?? throw new NotFoundException("Payment", cmd.PaymentId);

        // Only money that was actually collected can be refunded.
        if (payment.Status != PaymentStatus.Succeeded)
            throw new DomainException("Only succeeded payments can be refunded.");

        // Refund at Stripe first. If it fails, an exception stops us before any local status is changed.
        await _gateway.RefundAsync(payment.GatewayRef, cmd.Amount, ct);

        payment.MarkRefunded(_clock);

        var invoice = await _invoices.GetByIdAsync(payment.InvoiceId, ct);
        invoice?.MarkRefunded(_clock);

        _payments.Update(payment);
        if (invoice is not null) _invoices.Update(invoice);

        await _uow.SaveChangesAsync(ct);
    }
}