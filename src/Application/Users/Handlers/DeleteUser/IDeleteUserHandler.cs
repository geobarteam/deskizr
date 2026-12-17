using Deskizr.Application.Shared.Domain;
using Deskizr.Contracts.Users;
using LanguageExt;

namespace Deskizr.Application.Users.Handlers.DeleteUser;

/// <summary>An administrator deletes a user (roadmap item P-020).</summary>
public interface IDeleteUserHandler
{
    /// <summary>Back to the list after the delete, or for a user who does not exist; the user's page again for one's own account.</summary>
    Task<Either<Error, UserDeletedDto>> Handle(Contracts.Users.DeleteUser command, CancellationToken cancellationToken);
}
