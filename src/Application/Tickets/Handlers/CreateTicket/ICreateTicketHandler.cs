using Deskizr.Application.Shared.Domain;
using Deskizr.Contracts.Tickets;
using LanguageExt;

namespace Deskizr.Application.Tickets.Handlers.CreateTicket;

/// <summary>The new ticket form's post (roadmap item P-011).</summary>
public interface ICreateTicketHandler
{
    /// <summary>The ticket created; invalid, with its field, for an HTML text that holds nothing or a duration the culture cannot read.</summary>
    Task<Either<Error, CreatedTicketDto>> Handle(Contracts.Tickets.CreateTicket command, CancellationToken cancellationToken);
}
