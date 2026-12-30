using Deskizr.Application.Shared.Domain;
using LanguageExt;

namespace Deskizr.Application.Tickets.Handlers.ResetTicketLists;

/// <summary>Every list of the user back to its defaults (roadmap item P-008).</summary>
public interface IResetTicketListsHandler
{
    Task<Either<Error, Unit>> Handle(Contracts.Tickets.ResetTicketLists command, CancellationToken cancellationToken);
}
