namespace MediCare.SharedKernel;

/// <summary>
/// Base class for aggregate roots in the Domain-Driven Design sense.
/// Inherits <see cref="Entity"/> and adds a collection of domain events
/// that can be dispatched after the aggregate is persisted.
/// </summary>
public abstract class AggregateRoot : Entity, IAggregateRoot
{
    private readonly List<IDomainEvent> _domainEvents = [];

    public IReadOnlyCollection<IDomainEvent> DomainEvents
    {
        get
        {
            return _domainEvents.AsReadOnly();
        }
    }

    /// <summary>
    /// Records that something meaningful happened. Events are only collected here and are dispatched after
    /// the data is saved, so listeners never react to changes that were rolled back.
    /// </summary>
    protected void AddDomainEvent(IDomainEvent domainEvent)
    {
        _domainEvents.Add(domainEvent);
    }

    /// <summary>
    /// Called after the events have been dispatched so the same event is not published twice.
    /// </summary>
    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
    }
}