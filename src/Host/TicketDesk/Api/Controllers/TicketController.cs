using System.Security.Claims;
using Deskizr.Application.Tickets.Handlers.ChangeTicketSubscription;
using Deskizr.Application.Tickets.Queries.GetTicket;
using Deskizr.Contracts.Tickets;
using Deskizr.Contracts.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Deskizr.Host.TicketDesk.Api.Controllers;

/// <summary>
/// A ticket's page (roadmap item P-010; the original's <c>TicketController</c> under <c>TdAuthorize</c> for the ticket users): the ticket
/// with its partials' content in one answer (DEV-27), and the watch button, a JSON request (DEV-7). Any ticket user reads and watches any
/// ticket; a pending user is refused (BR-12).
/// </summary>
[ApiController]
[Authorize(Policy = TicketDeskPolicies.TicketUsers)]
[Route("api/ticket")]
public sealed class TicketController : ControllerBase
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet("{ticketId:int}")]
    public async Task<IActionResult> Get(int ticketId, [FromServices] IGetTicketQuery query, CancellationToken cancellationToken) =>
        (await query.Execute(
            new GetTicket(UserId, User.IsInRole(TicketDeskRoles.Administrators), User.IsInRole(TicketDeskRoles.HelpDeskUsers), ticketId),
            cancellationToken)).ToActionResult(this, Ok);

    [HttpPost("{ticketId:int}/change-subscription")]
    public async Task<IActionResult> ChangeSubscription(int ticketId, [FromServices] IChangeTicketSubscriptionHandler handler, CancellationToken cancellationToken) =>
        (await handler.Handle(new ChangeTicketSubscription(UserId, ticketId), cancellationToken)).ToActionResult(this, Ok);
}
