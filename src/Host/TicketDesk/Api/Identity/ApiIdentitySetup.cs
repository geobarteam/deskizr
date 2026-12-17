using Deskizr.Contracts.Users;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;

namespace Deskizr.Host.TicketDesk.Api.Identity;

/// <summary>
/// The API's sign-in (roadmap item P-004, DEV-6): one authentication scheme over the session token, which the API's cookie and the
/// bearer value beside it both carry (architecture rule, Session); the role lists of the original's <c>TdAuthorize</c> as policies;
/// every endpoint requires a signed-in user unless it says otherwise.
/// </summary>
public static class ApiIdentitySetup
{
    public const string Scheme = "TicketDeskSession";

    /// <summary>The API's session cookie: HttpOnly, Secure, SameSite=None, persistent only when remember me was checked.</summary>
    public const string SessionCookie = "TicketDesk.Session";

    public static WebApplicationBuilder AddApiIdentity(this WebApplicationBuilder builder)
    {
        builder.Services.AddAuthentication(Scheme).AddScheme<AuthenticationSchemeOptions, SessionAuthenticationHandler>(Scheme, null);
        builder.Services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder(Scheme).RequireAuthenticatedUser().Build())
            .AddPolicy(TicketDeskPolicies.SignedIn, policy => policy.RequireAuthenticatedUser())
            .AddPolicy(TicketDeskPolicies.TicketUsers, policy => policy.RequireRole(TicketDeskPolicies.Roles[TicketDeskPolicies.TicketUsers]))
            .AddPolicy(TicketDeskPolicies.Administrators, policy => policy.RequireRole(TicketDeskPolicies.Roles[TicketDeskPolicies.Administrators]));
        return builder;
    }

    public static WebApplication UseApiIdentity(this WebApplication app)
    {
        app.UseAuthentication();
        app.UseAuthorization();
        return app;
    }

    /// <summary>The cookie that carries a session, persistent until <paramref name="expires"/> when <paramref name="persistent"/>.</summary>
    public static void AppendSessionCookie(this HttpResponse response, string token, bool persistent, DateTimeOffset expires)
    {
        ArgumentNullException.ThrowIfNull(response);
        response.Cookies.Append(SessionCookie, token, CookieOptions(persistent ? expires : null));
    }

    public static void DeleteSessionCookie(this HttpResponse response)
    {
        ArgumentNullException.ThrowIfNull(response);
        response.Cookies.Delete(SessionCookie, CookieOptions(null));
    }

    /// <summary>The session token of a request: the bearer value when there is one, else the cookie's.</summary>
    public static string? SessionToken(this HttpRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var authorization = request.Headers.Authorization.ToString();
        const string Bearer = "Bearer ";
        return authorization.StartsWith(Bearer, StringComparison.OrdinalIgnoreCase)
            ? authorization[Bearer.Length..].Trim()
            : request.Cookies[SessionCookie];
    }

    private static CookieOptions CookieOptions(DateTimeOffset? expires) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.None,
        Path = "/",
        Expires = expires,
        IsEssential = true,
    };
}
