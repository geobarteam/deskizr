using Deskizr.Application.Shared.Domain;
using LanguageExt;

namespace Deskizr.Application.Users.Handlers.CreateUser;

/// <summary>An administrator creates a user (roadmap item P-020).</summary>
public interface ICreateUserHandler
{
    /// <summary>Done; invalid for a user name or an e-mail address another user has (one message per line, the user name's first).</summary>
    Task<Either<Error, Unit>> Handle(Contracts.Users.CreateUser command, CancellationToken cancellationToken);
}
