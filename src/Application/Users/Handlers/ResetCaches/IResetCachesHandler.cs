using Deskizr.Application.Shared.Domain;
using LanguageExt;

namespace Deskizr.Application.Users.Handlers.ResetCaches;

/// <summary>What the original's restart forgot, forgotten in place (roadmap item P-025, DEV-21).</summary>
public interface IResetCachesHandler
{
    Task<Either<Error, Unit>> Handle(Contracts.Users.ResetCaches command, CancellationToken cancellationToken);
}
