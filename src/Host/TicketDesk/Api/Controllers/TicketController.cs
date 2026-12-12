using System.Security.Claims;
using Deskizr.Application.Tickets.Handlers.ChangeTicketSubscription;
using Deskizr.Application.Tickets.Handlers.CreateTicket;
using Deskizr.Application.Tickets.Queries.GetNewTicketForm;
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
public sealed class TicketController(IConfiguration configuration) : ControllerBase
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    /// <summary>
    /// The new ticket form (roadmap item P-011, the original's <c>TicketController.New</c>): the help desk includes the administrators,
    /// as the original's <c>IsTdHelpDeskUser</c> does.
    /// </summary>
    [HttpGet("new")]
    public async Task<IActionResult> GetNewTicketForm([FromServices] IGetNewTicketFormQuery query, CancellationToken cancellationToken) =>
        (await query.Execute(
            new GetNewTicketForm(
                UserId,
                User.IsInRole(TicketDeskRoles.HelpDeskUsers) || User.IsInRole(TicketDeskRoles.Administrators),
                configuration.GetValue<bool>("TicketDesk:DemoModeEnabled")),
            cancellationToken)).ToActionResult(this, Ok);

    /// <summary>The form's post: 400 with each field's messages when it is not valid, the ticket created otherwise.</summary>
    [HttpPost("new")]
    public async Task<IActionResult> CreateTicket([FromBody] NewTicket ticket, [FromServices] ICreateTicketHandler handler, CancellationToken cancellationToken) =>
        (await handler.Handle(new CreateTicket(UserId, ticket), cancellationToken)).ToFormResult(this, Ok);

    [HttpGet("{ticketId:int}")]
    public async Task<IActionResult> Get(int ticketId, [FromServices] IGetTicketQuery query, CancellationToken cancellationToken) =>
        (await query.Execute(
            new GetTicket(UserId, User.IsInRole(TicketDeskRoles.Administrators), User.IsInRole(TicketDeskRoles.HelpDeskUsers), ticketId),
            cancellationToken)).ToActionResult(this, Ok);

    [HttpPost("{ticketId:int}/change-subscription")]
    public async Task<IActionResult> ChangeSubscription(int ticketId, [FromServices] IChangeTicketSubscriptionHandler handler, CancellationToken cancellationToken) =>
        (await handler.Handle(new ChangeTicketSubscription(UserId, ticketId), cancellationToken)).ToActionResult(this, Ok);
}
