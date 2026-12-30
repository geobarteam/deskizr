using Refit;

namespace Deskizr.Contracts.Users;

/// <summary>Who is signed in, sign-in and sign-out (DEV-6, DEV-7): the routes equal the controller's.</summary>
public interface IAuthApi
{
    /// <summary>200 with the session; 400 for an invalid login attempt or a missing field; 403 while the account is locked out.</summary>
    [Post("/api/auth/sign-in")]
    Task<IApiResponse<SessionDto>> SignInAsync([Body] SignIn command, CancellationToken cancellationToken);

    [Post("/api/auth/sign-out")]
    Task SignOutAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Public: a visitor registers. 200 with the session of the new user, signed in for the browser session; 400 with the message of each
    /// refusal as problem details; 403 while registration is off (DEV-9).
    /// </summary>
    [Post("/api/auth/register")]
    Task<SessionDto> RegisterAsync([Body] Register command, CancellationToken cancellationToken);

    /// <summary>Public: what the sign-in page and the layout show (the demo users in demo mode, the register links).</summary>
    [Get("/api/auth/sign-in-options")]
    Task<SignInOptionsDto> GetSignInOptionsAsync(CancellationToken cancellationToken);

    /// <summary>The signed-in user, or 401.</summary>
    [Get("/api/auth/me")]
    Task<IApiResponse<CurrentUserDto>> GetCurrentUserAsync(CancellationToken cancellationToken);
}
