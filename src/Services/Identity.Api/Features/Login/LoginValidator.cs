using FluentValidation;

namespace Identity.Api.Features.Login;

/// <summary>
/// Cheap input checks (non-empty, valid e-mail format) so obviously bad requests are rejected before touching
/// the database. The real check is the password hash comparison in the handler.
/// </summary>
public sealed class LoginValidator : AbstractValidator<LoginCommand>
{
    public LoginValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty().MinimumLength(6);
    }
}