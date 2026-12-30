using Deskizr.Application.Shared.Domain;
using Deskizr.Contracts.Tickets;
using LanguageExt;

namespace Deskizr.Application.Tickets.Queries.GetDeliveryProviderConfiguration;

/// <summary>A delivery provider's configuration page (roadmap item P-023).</summary>
public interface IGetDeliveryProviderConfigurationQuery
{
    Task<Either<Error, DeliveryProviderConfigurationDto>> Execute(Contracts.Tickets.GetDeliveryProviderConfiguration query, CancellationToken cancellationToken);
}
