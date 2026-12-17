using Deskizr.Application.Shared.Domain;
using LanguageExt;

namespace Deskizr.Application.Users.Handlers.EnsureBroadcastDestinations;

/// <summary>The new ticket broadcast's destinations at the API's start (roadmap item P-021).</summary>
public interface IEnsureBroadcastDestinationsHandler
{
    Task<Either<Error, Unit>> Handle(Contracts.Users.EnsureBroadcastDestinations command, CancellationToken cancellationToken);
}
