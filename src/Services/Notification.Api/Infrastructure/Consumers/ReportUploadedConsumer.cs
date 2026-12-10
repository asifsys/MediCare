using MassTransit;
using MediatR;
using Notification.Api.Features.Shared.CreateNotification;

namespace Notification.Api.Infrastructure.Consumers;

/// <summary>
/// Message this service expects when a report is uploaded. NOTE: no service publishes this event yet, and
/// MassTransit matches messages by full type name including namespace, so a publisher and this copy must
/// agree on both.
/// </summary>
public sealed record ReportUploadedIntegrationEvent(
    Guid ReportId, Guid PatientId, Guid DoctorId,
    string Title, DateTime OccurredOn);

/// <summary>
/// Tells the patient that a new report is available.
/// </summary>
public sealed class ReportUploadedConsumer : IConsumer<ReportUploadedIntegrationEvent>
{
    private readonly IMediator _mediator;
    public ReportUploadedConsumer(IMediator mediator)
    {
        _mediator = mediator;
    }

    public async Task Consume(ConsumeContext<ReportUploadedIntegrationEvent> ctx)
    {
        var m = ctx.Message;
        await _mediator.Send(new CreateNotificationCommand(
            UserId: m.PatientId,
            Title: "New report available",
            Body: $"A new report '{m.Title}' is available.",
            Category: "Report",
            DeepLink: $"/reports/{m.ReportId}"), ctx.CancellationToken);
    }
}