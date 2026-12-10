using MediatR;
using MediCare.Common.Time;
using Payment.Api.Domain;
using Payment.Api.Infrastructure.Repositories;

namespace Payment.Api.Features.HandleWebhook;

/// <summary>
/// Applies a Stripe result: marks the payment succeeded or failed and, on success, marks the invoice paid.
/// Unknown events and unknown payments are ignored so Stripe is not asked to retry them forever.
/// </summary>
public sealed class HandleStripeWebhookHandler : IRequestHandler<HandleStripeWebhookCommand>
{
    private readonly IPaymentRepository _payments;
    private readonly IInvoiceRepository _invoices;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;

    public HandleStripeWebhookHandler(
        IPaymentRepository payments, IInvoiceRepository invoices,
        IUnitOfWork uow, IClock clock)
    {
        (_payments, _invoices, _uow, _clock) = (payments, invoices, uow, clock);
    }

    public async Task Handle(HandleStripeWebhookCommand cmd, CancellationToken ct)
    {
        // Only the two events we care about are processed.
        if (cmd.EventType is not ("payment_intent.succeeded" or "payment_intent.payment_failed"))
            return;

        var payment = await _payments.GetByGatewayRefAsync(cmd.GatewayRef, ct);
        // A payment we do not know about is ignored, so Stripe does not retry it forever.
        if (payment is null) return;

        if (cmd.Success)
        {
            // The payment and its invoice are updated together in one save. NOTE: no integration event is
            // published here, so the Appointment service is not told that the appointment was paid.
            payment.Succeed(_clock);
            var invoice = await _invoices.GetByIdAsync(payment.InvoiceId, ct);
            invoice?.MarkPaid(payment.Id, _clock);
            if (invoice is not null) _invoices.Update(invoice);
        }
        else
        {
            payment.Fail(cmd.FailureReason ?? "Unknown", _clock);
        }

        _payments.Update(payment);
        await _uow.SaveChangesAsync(ct);
    }
}