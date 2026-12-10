namespace MediCare.SharedKernel;

/// <summary>
/// Marker interface for aggregate roots in the Domain-Driven Design sense.
/// An aggregate root is the only entity in its cluster that outside code
/// is allowed to hold a reference to. Repositories are defined per
/// aggregate root, not per child entity.
/// </summary>
public interface IAggregateRoot
{
    // Intentionally empty — this is a marker interface.
}
