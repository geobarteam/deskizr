using Deskizr.Application.Shared.Domain;
using LanguageExt;

namespace Deskizr.Application.Users.Handlers.SeedUsers;

/// <summary>Seeds the roles and, in demo mode, the demo users at a start of the API (roadmap item P-003).</summary>
public interface ISeedUsersHandler
{
    Task<Either<Error, Unit>> Handle(Contracts.Users.SeedUsers command, CancellationToken cancellationToken);
}
