using System.Security.Claims;
using System.Text.Encodings.Web;
using Deskizr.Application.Users.Handlers.AuthenticateSession;
using Deskizr.Contracts.Users;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Deskizr.Host.TicketDesk.Api.Identity;

/// <summary>
/// Authenticates a request by its session token (<see cref="ApiIdentitySetup.SessionToken"/>): the user's id, user name, display name
/// (as the original's given-name claim) and roles. A persistent session's cookie is written again when the session slid. An
/// unauthenticated call answers 401, a call without the role 403: never a redirect.
/// </summary>
public sealed class SessionAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IAuthenticateSessionHandler sessions) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var token = Request.SessionToken();
        if (string.IsNullOrEmpty(token))
        {
            return AuthenticateResult.NoResult();
        }

        var result = await sessions.Handle(new AuthenticateSession(token), Context.RequestAborted);
        return result.Match(
            Right: user =>
            {
                if (user.Persistent && Request.Cookies.ContainsKey(ApiIdentitySetup.SessionCookie))
                {
                    Response.AppendSessionCookie(token, persistent: true, user.Expires);
                }

                Claim[] claims =
                [
                    new(ClaimTypes.NameIdentifier, user.UserId),
                    new(ClaimTypes.Name, user.UserName),
                    new(ClaimTypes.GivenName, user.DisplayName),
                    .. user.Roles.Select(role => new Claim(ClaimTypes.Role, role)),
                ];
                var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, ApiIdentitySetup.Scheme));
                return AuthenticateResult.Success(new AuthenticationTicket(principal, ApiIdentitySetup.Scheme));
            },
            Left: _ => AuthenticateResult.Fail("No valid session."));
    }
}
