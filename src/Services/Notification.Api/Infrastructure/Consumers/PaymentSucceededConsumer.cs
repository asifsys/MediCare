using MassTransit;
using MediatR;
using Notification.Api.Features.Shared.CreateNotification;

namespace Notification.Api.Infrastructure.Consumers;

/// <summary>
/// Message this service expects when a payment succeeds. NOTE: no service publishes this event yet, and
/// MassTransit matches messages by full type name including namespace, so a publisher and this copy must
/// agree on both.
/// </summary>
public sealed record PaymentSucceededIntegrationEvent(
    Guid AppointmentId, Guid PatientId, Guid PaymentId,
    decimal Amount, DateTime OccurredOn);

/// <summary>
/// Sends the patient a payment receipt notification.
/// </summary>
public sealed class PaymentSucceededConsumer : IConsumer<PaymentSucceededIntegrationEvent>
{
    private readonly IMediator _mediator;
    public PaymentSucceededConsumer(IMediator mediator)
    {
        _mediator = mediator;
    }

    public async Task Consume(ConsumeContext<PaymentSucceededIntegrationEvent> ctx)
    {
        var m = ctx.Message;
        await _mediator.Send(new CreateNotificationCommand(
            UserId: m.PatientId,
            Title: "Payment received",
            Body: $"We received your payment of {m.Amount:C}.",
            Category: "Payment",
            DeepLink: "/payments/invoices"), ctx.CancellationToken);
    }
}