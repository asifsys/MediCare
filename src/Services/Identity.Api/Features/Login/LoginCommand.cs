using MediatR;

namespace Identity.Api.Features.Login
{
    /// <summary>
    /// Request to sign in. Requests are immutable records so the shape of a use case is separate from the
    /// code that handles it (MediatR command pattern).
    /// </summary>
    public sealed record LoginCommand(string Email, string Password): IRequest<Identity.Api.Features.AuthResult>;
}
