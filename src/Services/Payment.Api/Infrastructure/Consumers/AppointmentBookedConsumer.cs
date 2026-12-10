using MassTransit;
using MediatR;
using Payment.Api.Features.CreateInvoice;

namespace Payment.Api.Infrastructure.Consumers;

/// <summary>
/// Message this service expects when an appointment is booked. NOTE: Appointment.Api does not publish it yet,
/// and MassTransit matches messages by full type name including namespace, so the publisher and this copy
/// must agree on both.
/// </summary>
public sealed record AppointmentBookedIntegrationEvent(
    Guid AppointmentId, Guid PatientId, Guid DoctorId,
    DateTime ScheduledAtUtc, decimal ConsultationFee, DateTime OccurredOn);

/// <summary>
/// Raises an invoice automatically when an appointment is booked, so billing starts without the doctor or
/// patient doing anything.
/// </summary>
public sealed class AppointmentBookedConsumer : IConsumer<AppointmentBookedIntegrationEvent>
{
    private readonly IMediator _mediator;
    private readonly ILogger<AppointmentBookedConsumer> _log;

    public AppointmentBookedConsumer(IMediator mediator, ILogger<AppointmentBookedConsumer> log)
    {
        (_mediator, _log) = (mediator, log);
    }

    public async Task Consume(ConsumeContext<AppointmentBookedIntegrationEvent> ctx)
    {
        _log.LogInformation("AppointmentBooked received: {Id}", ctx.Message.AppointmentId);

        await _mediator.Send(new CreateInvoiceCommand(
            ctx.Message.AppointmentId,
            ctx.Message.PatientId,
            ctx.Message.ConsultationFee), ctx.CancellationToken);
    }
}