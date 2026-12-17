using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Users.Domain;
using Deskizr.Contracts.Users;
using LanguageExt;

namespace Deskizr.Application.Users.Handlers.AuthenticateSession;

/// <summary>The user of a request's session token, the session slid forward (DEV-6).</summary>
public interface IAuthenticateSessionHandler
{
    /// <summary>The session's user, or not found for a token of no valid session.</summary>
    Task<Either<Error, SessionUserDto>> Handle(Contracts.Users.AuthenticateSession command, CancellationToken cancellationToken);
}

/// <summary>
/// The original's application cookie, checked on every request (<c>App_Start/Startup.Auth.cs:36-48</c>): a session that was signed
/// out, expired, or whose user's security stamp changed since the sign-in is no session; a valid one slides 14 days forward.
/// </summary>
public sealed class AuthenticateSessionHandler(
    IUserRepository users,
    ISessionRepository sessions,
    ISessionTokenGateway tokens,
    IClock clock,
    IUnitOfWork unitOfWork) : IAuthenticateSessionHandler
{
    public async Task<Either<Error, SessionUserDto>> Handle(Contracts.Users.AuthenticateSession command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var now = clock.Now;
        var session = await sessions.FindByTokenHashAsync(tokens.HashOf(command.Token), cancellationToken);
        var user = session is null ? null : await users.FindByIdAsync(session.UserId, cancellationToken);
        if (session is null || user is null || !session.IsValidFor(user, now))
        {
            return Error.NotFound("No valid session.");
        }

        if (session.Slide(now))
        {
            await unitOfWork.SaveAsync(cancellationToken);
        }

        var roles = await users.RoleNamesAsync(user.Id, cancellationToken);
        return new SessionUserDto(user.Id, user.UserName, user.DisplayName, roles, session.Persistent, session.Expires);
    }
}
