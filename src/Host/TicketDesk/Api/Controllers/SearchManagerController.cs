using Deskizr.Application.Tickets.Handlers.RemoveSearchIndex;
using Deskizr.Application.Tickets.Handlers.UpdateSearchIndex;
using Deskizr.Contracts.Tickets;
using Deskizr.Contracts.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Deskizr.Host.TicketDesk.Api.Controllers;

/// <summary>
/// The search index management (roadmap item P-017; the original's <c>SearchManagerController</c>, for administrators): the index removed,
/// or rebuilt from every ticket; POSTs in place of the original's GET links (DEV-7).
/// </summary>
[ApiController]
[Authorize(Policy = TicketDeskPolicies.Administrators)]
[Route("api/admin/search-manager")]
public sealed class SearchManagerController : ControllerBase
{
    [HttpPost("remove-index")]
    public async Task<IActionResult> RemoveIndex([FromServices] IRemoveSearchIndexHandler handler, CancellationToken cancellationToken) =>
        (await handler.Handle(new RemoveSearchIndex(), cancellationToken)).ToActionResult(this, _ => NoContent());

    /// <summary>The original's <c>PopulateIndex</c>: every ticket into the index, which the rebuild empties first.</summary>
    [HttpPost("populate-index")]
    public async Task<IActionResult> PopulateIndex([FromServices] IUpdateSearchIndexHandler handler, CancellationToken cancellationToken) =>
        (await handler.Handle(new UpdateSearchIndex(null), cancellationToken)).ToActionResult(this, _ => NoContent());
}
