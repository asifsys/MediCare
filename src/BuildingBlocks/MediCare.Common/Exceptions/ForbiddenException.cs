namespace MediCare.Common.Exceptions;

/// <summary>
/// The caller is signed in but is not allowed to perform this action, for example a patient trying to read
/// another patient's report. Intended to surface as HTTP 403. It is separate from UnauthorizedException (401)
/// so clients know whether logging in again would help.
/// </summary>
public class ForbiddenException : Exception
{
    public ForbiddenException() : base("Insufficient permissions.") { }

    public ForbiddenException(string message) : base(message) { }

    public ForbiddenException(string message, Exception inner) : base(message, inner) { }
}