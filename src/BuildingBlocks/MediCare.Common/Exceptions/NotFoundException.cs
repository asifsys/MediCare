namespace MediCare.Common.Exceptions;

/// <summary>
/// The requested record does not exist. Intended to surface as HTTP 404. The (entity, id) constructor
/// produces one consistent message format across every service.
/// </summary>
public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message) { }

    public NotFoundException(string entity, object id)
        : base($"{entity} '{id}' was not found.") { }
}