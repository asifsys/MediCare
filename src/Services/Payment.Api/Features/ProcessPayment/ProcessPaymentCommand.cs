using MediatR;

namespace Payment.Api.Features.ProcessPayment;

/// <summary>
/// Request to start paying an invoice. The idempotency key makes retries safe.
/// </summary>
public sealed record ProcessPaymentCommand(  Guid InvoiceId, string IdempotencyKey) : IRequest<ProcessPaymentResult>;

/// <summary>
/// What the browser needs to complete the payment with Stripe: the payment id, gateway reference and the
/// client secret.
/// </summary>
public sealed record ProcessPaymentResult(
    Guid PaymentId, string GatewayRef, string ClientSecret, string Status);