using Deskizr.Application.Shared.Domain;
using LanguageExt;

namespace Deskizr.Application.Users.Handlers.SignOutSession;

/// <summary>Sign-out (the original's <c>UserController.SignOut</c>, <c>UserController.cs:193-198</c>): the session ends (DEV-6).</summary>
public interface ISignOutSessionHandler
{
    Task<Either<Error, Unit>> Handle(Contracts.Users.SignOutSession command, CancellationToken cancellationToken);
}
