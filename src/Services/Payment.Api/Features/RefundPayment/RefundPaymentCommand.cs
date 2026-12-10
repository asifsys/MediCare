using MediatR;

namespace Payment.Api.Features.RefundPayment;

/// <summary>
/// Request to refund a payment, fully or partly, with a reason.
/// </summary>
public sealed record RefundPaymentCommand(Guid PaymentId, decimal? Amount, string Reason) : IRequest;