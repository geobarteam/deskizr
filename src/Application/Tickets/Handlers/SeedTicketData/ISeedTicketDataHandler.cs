using Deskizr.Application.Shared.Domain;
using LanguageExt;

namespace Deskizr.Application.Tickets.Handlers.SeedTicketData;

/// <summary>Seeds the domain data at a start of the API (roadmap item P-003).</summary>
public interface ISeedTicketDataHandler
{
    Task<Either<Error, Unit>> Handle(Contracts.Tickets.SeedTicketData command, CancellationToken cancellationToken);
}
