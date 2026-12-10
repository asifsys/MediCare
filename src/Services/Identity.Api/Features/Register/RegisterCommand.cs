using MediatR;
using Microsoft.Identity.Client.NativeInterop;

namespace Identity.Api.Features.Register
{
    /// <summary>
    /// Request to create a new account and sign it in immediately.
    /// </summary>
    public sealed record RegisterCommand(string Email, string Password, string FullName,  string Role) : IRequest<AuthResult>;
}