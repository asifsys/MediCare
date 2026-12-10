
namespace MediCare.Common.Exceptions;

/// <summary>
/// The caller is not authenticated or the credentials are wrong, for example a failed login. Intended to
/// surface as HTTP 401 so the client knows it must (re)authenticate.
/// </summary>
public class UnauthorizedException : Exception
{
    public UnauthorizedException() : base("Authentication required.") { }

    public UnauthorizedException(string message) : base(message) { }

    public UnauthorizedException(string message, Exception inner) : base(message, inner) { }
}