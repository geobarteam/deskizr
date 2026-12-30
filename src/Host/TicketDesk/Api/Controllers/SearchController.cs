using System.Security.Claims;
using Deskizr.Application.Tickets.Queries.SearchTickets;
using Deskizr.Contracts.Tickets;
using Deskizr.Contracts.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Deskizr.Host.TicketDesk.Api.Controllers;

/// <summary>
/// The search (roadmap item P-016; the original's <c>SearchController</c>, for the ticket users): the tickets found for the term in the
/// user's selected project. The client's page reads the term from its own address, <c>/search?term=</c> or <c>/search/{term}</c>.
/// </summary>
[ApiController]
[Authorize(Policy = TicketDeskPolicies.TicketUsers)]
[Route("api/search")]
public sealed class SearchController : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Search([FromQuery] string? term, [FromServices] ISearchTicketsQuery query, CancellationToken cancellationToken) =>
        (await query.Execute(new SearchTickets(User.FindFirstValue(ClaimTypes.NameIdentifier)!, term), cancellationToken)).ToActionResult(this, Ok);
}
