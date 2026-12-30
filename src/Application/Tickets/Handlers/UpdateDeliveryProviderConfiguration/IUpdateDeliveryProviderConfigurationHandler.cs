using Deskizr.Application.Shared.Domain;
using LanguageExt;

namespace Deskizr.Application.Tickets.Handlers.UpdateDeliveryProviderConfiguration;

/// <summary>A delivery provider's configuration saved (roadmap item P-023).</summary>
public interface IUpdateDeliveryProviderConfigurationHandler
{
    Task<Either<Error, Unit>> Handle(Contracts.Tickets.UpdateDeliveryProviderConfiguration command, CancellationToken cancellationToken);
}
