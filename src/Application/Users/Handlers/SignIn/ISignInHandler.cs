using Deskizr.Application.Shared.Domain;
using Deskizr.Contracts.Users;
using LanguageExt;

namespace Deskizr.Application.Users.Handlers.SignIn;

/// <summary>Sign-in by user name or e-mail address and password (roadmap item P-004).</summary>
public interface ISignInHandler
{
    /// <summary>The new session; invalid for a wrong user or password, forbidden while the account is locked out.</summary>
    Task<Either<Error, SessionDto>> Handle(Contracts.Users.SignIn command, CancellationToken cancellationToken);
}
