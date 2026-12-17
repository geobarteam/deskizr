using Deskizr.Application.Shared.Domain;
using LanguageExt;

namespace Deskizr.Application.Tickets.Handlers.RemoveAllData;

/// <summary>"Remove Demo Data" for the domain and the push notifications (roadmap item P-025).</summary>
public interface IRemoveAllDataHandler
{
    Task<Either<Error, Unit>> Handle(Contracts.Tickets.RemoveAllData command, CancellationToken cancellationToken);
}
