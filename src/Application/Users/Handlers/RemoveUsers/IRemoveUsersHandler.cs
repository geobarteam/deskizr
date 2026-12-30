using Deskizr.Application.Shared.Domain;
using LanguageExt;

namespace Deskizr.Application.Users.Handlers.RemoveUsers;

/// <summary>"Remove Demo Data" for the users (roadmap item P-025).</summary>
public interface IRemoveUsersHandler
{
    Task<Either<Error, Unit>> Handle(Contracts.Users.RemoveUsers command, CancellationToken cancellationToken);
}
