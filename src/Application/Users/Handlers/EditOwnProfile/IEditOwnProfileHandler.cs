using Deskizr.Application.Shared.Domain;
using LanguageExt;

namespace Deskizr.Application.Users.Handlers.EditOwnProfile;

/// <summary>The signed-in user changes their e-mail address and display name (roadmap item P-005).</summary>
public interface IEditOwnProfileHandler
{
    /// <summary>Done; invalid for a demo user in demo mode and for an e-mail address another user has.</summary>
    Task<Either<Error, Unit>> Handle(Contracts.Users.EditOwnProfile command, CancellationToken cancellationToken);
}
