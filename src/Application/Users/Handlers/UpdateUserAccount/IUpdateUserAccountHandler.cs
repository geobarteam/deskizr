using Deskizr.Application.Shared.Domain;
using LanguageExt;

namespace Deskizr.Application.Users.Handlers.UpdateUserAccount;

/// <summary>An administrator saves a user's account (roadmap item P-020).</summary>
public interface IUpdateUserAccountHandler
{
    /// <summary>Done; not found for a user who does not exist; invalid with each message of the refusal, one per line.</summary>
    Task<Either<Error, Unit>> Handle(Contracts.Users.UpdateUserAccount command, CancellationToken cancellationToken);
}
