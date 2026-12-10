using MassTransit;
using MediatR;
using Notification.Api.Features.Shared.CreateNotification;

namespace Notification.Api.Infrastructure.Consumers;

/// <summary>
/// Message this service expects when an appointment is booked. NOTE: no service publishes this event yet, and
/// MassTransit matches messages by full type name including namespace, so a publisher and this copy must
/// agree on both.
/// </summary>
public sealed record AppointmentBookedIntegrationEvent(
    Guid AppointmentId, Guid PatientId, Guid DoctorId,
    DateTime ScheduledAtUtc, decimal ConsultationFee, DateTime OccurredOn);

/// <summary>
/// Tells the patient that their appointment was booked. Consumers like this turn events from other services
/// into user-facing notifications, so Notification is the only service that knows how to talk to users.
/// </summary>
public sealed class AppointmentBookedConsumer : IConsumer<AppointmentBookedIntegrationEvent>
{
    private readonly IMediator _mediator;
    public AppointmentBookedConsumer(IMediator mediator)
    {
        _mediator = mediator;
    }

    public async Task Consume(ConsumeContext<AppointmentBookedIntegrationEvent> ctx)
    {
        var m = ctx.Message;
        await _mediator.Send(new CreateNotificationCommand(
            UserId: m.PatientId,
            Title: "Appointment confirmed",
            Body: $"Your appointment on {m.ScheduledAtUtc:u} has been booked.",
            Category: "Appointment",
            DeepLink: $"/appointments/{m.AppointmentId}"), ctx.CancellationToken);
    }
}