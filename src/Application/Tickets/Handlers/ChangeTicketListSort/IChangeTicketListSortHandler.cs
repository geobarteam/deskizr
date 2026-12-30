using Deskizr.Application.Shared.Domain;
using LanguageExt;

namespace Deskizr.Application.Tickets.Handlers.ChangeTicketListSort;

/// <summary>A header's click: a list's sort kept in the user's settings (roadmap item P-008).</summary>
public interface IChangeTicketListSortHandler
{
    /// <summary>Done; not found for a list the user has not, invalid for a column no header names.</summary>
    Task<Either<Error, Unit>> Handle(Contracts.Tickets.ChangeTicketListSort command, CancellationToken cancellationToken);
}
