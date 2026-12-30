using Deskizr.Application.Tickets.Handlers.UpdateApplicationSettings;
using Deskizr.Application.Tickets.Queries.GetApplicationSettings;
using Deskizr.Contracts.Tickets;
using Deskizr.Contracts.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Deskizr.Host.TicketDesk.Api.Controllers;

/// <summary>
/// The application settings (roadmap item P-019; the original's <c>ApplicationSettingsController</c>, for administrators): the page and
/// its save, a JSON request in place of the form post (DEV-7).
/// </summary>
[ApiController]
[Authorize(Policy = TicketDeskPolicies.Administrators)]
[Route("api/admin/application-settings")]
public sealed class ApplicationSettingsController : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get([FromServices] IGetApplicationSettingsQuery query, CancellationToken cancellationToken) =>
        (await query.Execute(new GetApplicationSettings(), cancellationToken)).ToActionResult(this, Ok);

    [HttpPost]
    public async Task<IActionResult> Update(ApplicationSettingsForm form, [FromServices] IUpdateApplicationSettingsHandler handler, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(form);
        return (await handler.Handle(new UpdateApplicationSettings(form), cancellationToken)).ToActionResult(this, Ok);
    }
}
