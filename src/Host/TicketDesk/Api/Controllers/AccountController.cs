using System.Security.Claims;
using Deskizr.Application.Users.Handlers.ChangeOwnPassword;
using Deskizr.Application.Users.Handlers.EditOwnProfile;
using Deskizr.Application.Users.Queries.GetOwnProfile;
using Deskizr.Contracts.Users;
using Deskizr.Host.TicketDesk.Api.Hosting;
using Deskizr.Host.TicketDesk.Api.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Deskizr.Host.TicketDesk.Api.Controllers;

/// <summary>
/// The signed-in user's own account (roadmap item P-005; the original's <c>AccountController</c>, any signed-in user): the profile, the
/// password change and the profile's post, each a JSON request (DEV-7). A form the rules refuse answers 400 with each field's message
/// before the action, as the original's <c>ModelState</c> check comes first. Demo mode is the original's setting.
/// </summary>
[ApiController]
[Authorize(Policy = TicketDeskPolicies.SignedIn)]
[Route("api/account")]
public sealed class AccountController(IOptions<TicketDeskOptions> options) : ControllerBase
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    private bool DemoMode => options.Value.DemoModeEnabled;

    [HttpGet("profile")]
    public async Task<IActionResult> Profile([FromServices] IGetOwnProfileQuery query, CancellationToken cancellationToken) =>
        (await query.Execute(new GetOwnProfile(UserId), cancellationToken)).ToActionResult(this, Ok);

    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangePassword form, [FromServices] IChangeOwnPasswordHandler handler, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(form);
        var command = new ChangeOwnPassword(UserId, Request.SessionToken()!, form.OldPassword!, form.NewPassword!, DemoMode);
        return (await handler.Handle(command, cancellationToken)).ToActionResult(this, session =>
        {
            Response.AppendSessionCookie(session.Token, session.Persistent, session.Expires);
            return Ok(session);
        });
    }

    [HttpPost("edit-profile")]
    public async Task<IActionResult> EditProfile(
        [FromBody] EditProfile form, [FromServices] IEditOwnProfileHandler handler, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(form);
        var command = new EditOwnProfile(UserId, form.Email!, form.DisplayName!, DemoMode);
        return (await handler.Handle(command, cancellationToken)).ToActionResult(this, _ => NoContent());
    }
}
