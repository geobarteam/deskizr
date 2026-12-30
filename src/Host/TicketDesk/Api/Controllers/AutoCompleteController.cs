using Deskizr.Application.Tickets.Queries.GetTagList;
using Deskizr.Contracts.Tickets;
using Deskizr.Contracts.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Deskizr.Host.TicketDesk.Api.Controllers;

/// <summary>
/// The tag picker's suggestions (roadmap item P-007; the original's <c>AutoCompleteController</c>, for the ticket users). The term is
/// read as it stands in the query: an empty term is a term, as the original's binding keeps it, and no term is none.
/// </summary>
[ApiController]
[Authorize(Policy = TicketDeskPolicies.TicketUsers)]
[Route("api/auto-complete")]
public sealed class AutoCompleteController : ControllerBase
{
    [HttpGet("tag-list")]
    public async Task<IActionResult> TagList([FromServices] IGetTagListQuery query, CancellationToken cancellationToken)
    {
        var term = Request.Query.TryGetValue("term", out var values) ? values.ToString() : null;
        return (await query.Execute(new GetTagList(term), cancellationToken)).ToActionResult(this, Ok);
    }
}
