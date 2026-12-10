namespace MediCare.Common.Exceptions;

/// <summary>
/// Thrown by domain entities when a business rule would be broken, such as an illegal status change. It keeps
/// the rules inside the domain model while the domain code stays free of any HTTP knowledge; the API layer
/// decides how to present it to the client.
/// </summary>
public class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
    public DomainException(string message, Exception inner) : base(message, inner) { }
}