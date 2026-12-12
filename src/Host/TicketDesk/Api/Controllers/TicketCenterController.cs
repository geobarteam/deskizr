using System.Security.Claims;
using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Handlers.ChangeTicketListFilter;
using Deskizr.Application.Tickets.Handlers.ChangeTicketListSort;
using Deskizr.Application.Tickets.Handlers.ResetTicketLists;
using Deskizr.Application.Tickets.Queries.GetTicketList;
using Deskizr.Contracts.Tickets;
using Deskizr.Contracts.Users;
using LanguageExt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Deskizr.Host.TicketDesk.Api.Controllers;

/// <summary>
/// The ticket center (roadmap item P-008; the original's <c>TicketCenterController</c>, for the ticket users): a page of one of the
/// signed-in user's lists, and the filter bar's post, a header's click and the reset of the lists, each kept in the user's settings and
/// each a JSON request (DEV-7) in place of the original's Ajax partials and its reset link (DEV-27). A filter or a sort answers the list
/// as it then is, as the original's partial did. The help desk users and the administrators have the help desk's lists.
/// </summary>
[ApiController]
[Authorize(Policy = TicketDeskPolicies.TicketUsers)]
[Route("api/tickets")]
public sealed class TicketCenterController : ControllerBase
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    private bool IsHelpDeskUser => User.IsInRole(TicketDeskRoles.HelpDeskUsers) || User.IsInRole(TicketDeskRoles.Administrators);

    [HttpGet("list")]
    public async Task<IActionResult> List(
        [FromQuery] string? listName, [FromQuery] int page, [FromServices] IGetTicketListQuery query, CancellationToken cancellationToken) =>
        (await query.Execute(new GetTicketList(UserId, IsHelpDeskUser, listName, page), cancellationToken)).ToActionResult(this, Ok);

    [HttpPost("filter")]
    public async Task<IActionResult> Filter(
        [FromBody] FilterTicketList form,
        [FromServices] IChangeTicketListFilterHandler handler,
        [FromServices] IGetTicketListQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(form);
        return Refusal(await handler.Handle(new ChangeTicketListFilter(UserId, IsHelpDeskUser, form), cancellationToken))
            ?? (await query.Execute(new GetTicketList(UserId, IsHelpDeskUser, form.ListName, 1), cancellationToken)).ToActionResult(this, Ok);
    }

    [HttpPost("sort")]
    public async Task<IActionResult> Sort(
        [FromBody] SortTicketList form,
        [FromServices] IChangeTicketListSortHandler handler,
        [FromServices] IGetTicketListQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(form);
        return Refusal(await handler.Handle(new ChangeTicketListSort(UserId, IsHelpDeskUser, form), cancellationToken))
            ?? (await query.Execute(new GetTicketList(UserId, IsHelpDeskUser, form.ListName, form.Page), cancellationToken)).ToActionResult(this, Ok);
    }

    [HttpPost("reset-user-lists")]
    public async Task<IActionResult> ResetUserLists([FromServices] IResetTicketListsHandler handler, CancellationToken cancellationToken) =>
        (await handler.Handle(new ResetTicketLists(UserId, IsHelpDeskUser), cancellationToken)).ToActionResult(this, _ => NoContent());

    /// <summary>The problem details of a change the handler refused, or null when it was made.</summary>
    private IActionResult? Refusal(Either<Error, Unit> changed) =>
        changed.MatchUnsafe(Right: _ => (IActionResult?)null, Left: error => Problem(statusCode: ApiErrorMapping.StatusOf(error.Kind), title: error.Message));
}
