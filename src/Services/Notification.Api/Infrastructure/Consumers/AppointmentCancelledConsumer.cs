using MassTransit;
using MediatR;
using Notification.Api.Features.Shared.CreateNotification;

namespace Notification.Api.Infrastructure.Consumers;

/// <summary>
/// Message this service expects when an appointment is cancelled. NOTE: no service publishes this event yet,
/// and MassTransit matches messages by full type name including namespace, so a publisher and this copy must
/// agree on both.
/// </summary>
public sealed record AppointmentCancelledIntegrationEvent(
    Guid AppointmentId, Guid PatientId, Guid DoctorId,
    string Reason, DateTime OccurredOn);

/// <summary>
/// Tells the patient that an appointment was cancelled and why.
/// </summary>
public sealed class AppointmentCancelledConsumer : IConsumer<AppointmentCancelledIntegrationEvent>
{
    private readonly IMediator _mediator;
    public AppointmentCancelledConsumer(IMediator mediator)
    {
        _mediator = mediator;
    }

    public async Task Consume(ConsumeContext<AppointmentCancelledIntegrationEvent> ctx)
    {
        var m = ctx.Message;
        await _mediator.Send(new CreateNotificationCommand(
            UserId: m.PatientId,
            Title: "Appointment cancelled",
            Body: $"Appointment {m.AppointmentId} was cancelled. Reason: {m.Reason}",
            Category: "Appointment",
            DeepLink: $"/appointments/{m.AppointmentId}"), ctx.CancellationToken);
    }
}