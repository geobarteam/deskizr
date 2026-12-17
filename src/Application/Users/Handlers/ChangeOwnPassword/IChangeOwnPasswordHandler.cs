using Deskizr.Application.Shared.Domain;
using Deskizr.Contracts.Users;
using LanguageExt;

namespace Deskizr.Application.Users.Handlers.ChangeOwnPassword;

/// <summary>The signed-in user changes their password (roadmap item P-005).</summary>
public interface IChangeOwnPasswordHandler
{
    /// <summary>The session of the request, kept for the browser session; invalid in demo mode and for a wrong current password.</summary>
    Task<Either<Error, SessionDto>> Handle(Contracts.Users.ChangeOwnPassword command, CancellationToken cancellationToken);
}
