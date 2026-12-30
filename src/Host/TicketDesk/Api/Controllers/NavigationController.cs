using System.Security.Claims;
using Deskizr.Application.Tickets.Handlers.ChangeSelectedProject;
using Deskizr.Application.Tickets.Queries.GetProjectMenu;
using Deskizr.Contracts.Tickets;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Deskizr.Host.TicketDesk.Api.Controllers;

/// <summary>
/// The project selection (roadmap item P-009; the original's <c>NavigationController</c>): the project menu of the signed-in bar and
/// the choice of a project. Every signed-in user has them, as the original's bar shows the menu to every signed-in user; an anonymous
/// visitor is refused, where the original's change-project had no authorization (DEV-10). The choice is a JSON request (DEV-7).
/// </summary>
[ApiController]
[Authorize]
[Route("api/navigation")]
public sealed class NavigationController : ControllerBase
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet("project-menu")]
    public async Task<IActionResult> ProjectMenu([FromServices] IGetProjectMenuQuery query, CancellationToken cancellationToken) =>
        (await query.Execute(new GetProjectMenu(UserId), cancellationToken)).ToActionResult(this, Ok);

    [HttpPost("change-project")]
    public async Task<IActionResult> ChangeProject(
        [FromBody] ChangeProject form, [FromServices] IChangeSelectedProjectHandler handler, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(form);
        return (await handler.Handle(new ChangeSelectedProject(UserId, form.ProjectId), cancellationToken)).ToActionResult(this, _ => NoContent());
    }
}
