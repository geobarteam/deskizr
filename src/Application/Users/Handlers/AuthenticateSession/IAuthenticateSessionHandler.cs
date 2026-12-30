using Deskizr.Application.Shared.Domain;
using Deskizr.Contracts.Users;
using LanguageExt;

namespace Deskizr.Application.Users.Handlers.AuthenticateSession;

/// <summary>The user of a request's session token, the session slid forward (DEV-6).</summary>
public interface IAuthenticateSessionHandler
{
    /// <summary>The session's user, or not found for a token of no valid session.</summary>
    Task<Either<Error, SessionUserDto>> Handle(Contracts.Users.AuthenticateSession command, CancellationToken cancellationToken);
}
