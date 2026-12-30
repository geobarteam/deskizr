using Deskizr.Application.Shared.Domain;
using LanguageExt;

namespace Deskizr.Application.Tickets.Handlers.ChangeTicketListFilter;

/// <summary>The filter bar's post: a list's page size and filters kept in the user's settings (roadmap item P-008).</summary>
public interface IChangeTicketListFilterHandler
{
    /// <summary>Done; not found for a list the user has not, invalid for a page size below 1.</summary>
    Task<Either<Error, Unit>> Handle(Contracts.Tickets.ChangeTicketListFilter command, CancellationToken cancellationToken);
}
