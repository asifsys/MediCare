namespace Appointment.Api.Domain;

/// <summary>
/// Hand-written outbox record (table AppOutboxMessages). The code does not read or write it at the moment;
/// event delivery is handled by MassTransit's own outbox tables configured in Program.cs.
/// </summary>
public class OutboxMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string EventType { get; set; } = default!;
    public string Payload { get; set; } = default!;
    public DateTime OccurredOn { get; set; }
    public DateTime? ProcessedOn { get; set; }
    public string? CorrelationId { get; set; }
}