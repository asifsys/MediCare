using MediatR;

namespace MediCare.SharedKernel;

/// <summary>
/// Marker for domain events: facts that happened inside an aggregate, such as 'appointment booked'. It
/// extends MediatR's INotification, so events can be published in-process and other parts react without the
/// aggregate knowing about them.
/// </summary>
public interface IDomainEvent : INotification { }