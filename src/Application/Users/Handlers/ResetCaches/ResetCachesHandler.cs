using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Users.Domain;
using LanguageExt;

namespace Deskizr.Application.Users.Handlers.ResetCaches;

/// <summary>What the original's restart forgot, forgotten in place (roadmap item P-025, DEV-21).</summary>
public interface IResetCachesHandler
{
    Task<Either<Error, Unit>> Handle(Contracts.Users.ResetCaches command, CancellationToken cancellationToken);
}

/// <summary>
/// After "Remove Demo Data" or "Create Demo Data" the original unloads its application domain (<c>DataManagementController.cs:58, 72</c>),
/// which empties its memory cache; the port empties its own, so the user display names are read again.
/// </summary>
public sealed class ResetCachesHandler(IMemoryCacheGateway cache) : IResetCachesHandler
{
    public Task<Either<Error, Unit>> Handle(Contracts.Users.ResetCaches command, CancellationToken cancellationToken)
    {
        cache.Clear();
        return Task.FromResult<Either<Error, Unit>>(Unit.Default);
    }
}
