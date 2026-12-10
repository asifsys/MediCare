namespace MediCare.Common.Exceptions;

/// <summary>
/// Thrown when a request is valid but clashes with the current state of the system, for example booking a
/// time slot that was just taken or registering an e-mail that already exists.
///
/// Intended to surface as HTTP 409 so the client can refresh and retry instead of treating it as a server
/// bug.
/// </summary>
public class ConflictException : Exception
{
    public ConflictException() : base("A conflict occurred.") { }
    public ConflictException(string message) : base(message) { }
    public ConflictException(string message, Exception inner) : base(message, inner) { }
}