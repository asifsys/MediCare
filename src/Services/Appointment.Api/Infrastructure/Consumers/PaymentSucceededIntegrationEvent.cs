using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Appointment.Api.Infrastructure.Consumers;

/// <summary>
/// Message this service expects from the Payment service when a payment succeeds. NOTE: Payment.Api does not
/// publish it yet, and MassTransit matches messages by full type name including namespace, so a publisher and
/// this copy only connect if both use the same namespace and name (or share one contracts assembly).
/// </summary>
public sealed record PaymentSucceededIntegrationEvent(
    Guid AppointmentId, Guid PaymentId, decimal Amount, DateTime OccurredOn);

/// <summary>
/// Reacts to a successful payment by confirming the appointment automatically, so patients do not wait for a
/// manual confirmation after paying.
/// </summary>
public sealed class PaymentSucceededConsumer : IConsumer<PaymentSucceededIntegrationEvent>
{
    private readonly IMediator _mediator;
    private readonly ILogger<PaymentSucceededConsumer> _log;

    public PaymentSucceededConsumer(IMediator mediator, ILogger<PaymentSucceededConsumer> log)
    {
        (_mediator, _log) = (mediator, log);
    }

    public async Task Consume(ConsumeContext<PaymentSucceededIntegrationEvent> ctx)
    {
        _log.LogInformation("PaymentSucceeded received for appointment {AppointmentId}",
            ctx.Message.AppointmentId);

        // Auto-confirm the appointment
        // Go through the normal Confirm use case so the same status rules and audit history apply. If the
        // appointment is no longer Pending, the domain rule rejects it.
        await _mediator.Send(new Features.ConfirmAppointment.ConfirmAppointmentCommand(
            ctx.Message.AppointmentId,
            Guid.Empty,               // system
            "Auto-confirmed after payment"), ctx.CancellationToken);
    }
}