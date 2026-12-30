using Deskizr.Application.Shared.Domain;
using Deskizr.Contracts.Users;
using LanguageExt;

namespace Deskizr.Application.Users.Handlers.RegisterUser;

/// <summary>A visitor registers (roadmap item P-006).</summary>
public interface IRegisterUserHandler
{
    /// <summary>
    /// The session of the new user, for the browser session; invalid for a user name or an e-mail address another user has (one message
    /// per line, the user name's first); forbidden while registration is off (DEV-9).
    /// </summary>
    Task<Either<Error, SessionDto>> Handle(Contracts.Users.RegisterUser command, CancellationToken cancellationToken);
}
