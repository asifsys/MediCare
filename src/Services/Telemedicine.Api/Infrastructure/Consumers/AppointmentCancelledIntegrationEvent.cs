using MassTransit;
using MediatR;
using Telemedicine.Api.Features.EndSession;

namespace Telemedicine.Api.Infrastructure.Consumers;

/// <summary>
/// Message this service expects when an appointment is cancelled. NOTE: no service publishes it yet, and
/// MassTransit matches messages by full type name including namespace, so a publisher and this copy must
/// agree on both.
/// </summary>
public sealed record AppointmentCancelledIntegrationEvent(
    Guid AppointmentId, Guid PatientId, Guid DoctorId,
    string Reason, DateTime OccurredOn);

/// <summary>
/// Closes the video session when its appointment is cancelled, so a cancelled visit cannot continue.
/// </summary>
public sealed class AppointmentCancelledConsumer : IConsumer<AppointmentCancelledIntegrationEvent>
{
    private readonly IMediator _mediator;
    private readonly ILogger<AppointmentCancelledConsumer> _log;

    public AppointmentCancelledConsumer(IMediator mediator, ILogger<AppointmentCancelledConsumer> log)
    {
        (_mediator, _log) = (mediator, log);
    }

    public async Task Consume(ConsumeContext<AppointmentCancelledIntegrationEvent> ctx)
    {
        _log.LogInformation(
            "AppointmentCancelled received: {AppointmentId}", ctx.Message.AppointmentId);

        // End any active session for this appointment
        await _mediator.Send(
            new EndSessionByAppointmentCommand(ctx.Message.AppointmentId),
            ctx.CancellationToken);
    }
}