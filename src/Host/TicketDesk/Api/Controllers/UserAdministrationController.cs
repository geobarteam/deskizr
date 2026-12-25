using System.Security.Claims;
using Deskizr.Application.Users.Handlers.CreateUser;
using Deskizr.Application.Users.Handlers.DeleteUser;
using Deskizr.Application.Users.Handlers.UpdateUserAccount;
using Deskizr.Application.Users.Queries.GetUserEdit;
using Deskizr.Application.Users.Queries.GetUserList;
using Deskizr.Contracts.Users;
using Deskizr.Host.TicketDesk.Api.Hosting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Deskizr.Host.TicketDesk.Api.Controllers;

/// <summary>
/// The user administration (roadmap item P-020; the original's <c>UserAdministrationController</c>, for administrators): the list, a
/// user's page, its save and its delete, and a new user, each post a JSON request (DEV-7). A form the rules refuse answers 400 with each
/// field's message before the action, as the original's <c>ModelState</c> check comes first. Demo mode is the original's setting.
/// </summary>
[ApiController]
[Authorize(Policy = TicketDeskPolicies.Administrators)]
[Route("api/admin")]
public sealed class UserAdministrationController(IOptions<TicketDeskOptions> options) : ControllerBase
{
    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    private bool DemoMode => options.Value.DemoModeEnabled;

    [HttpGet("users")]
    public async Task<IActionResult> Users([FromQuery] int page, [FromServices] IGetUserListQuery query, CancellationToken cancellationToken) =>
        (await query.Execute(new GetUserList(page), cancellationToken)).ToActionResult(this, Ok);

    [HttpGet("users/{id}")]
    public async Task<IActionResult> Account(string id, [FromServices] IGetUserEditQuery query, CancellationToken cancellationToken) =>
        (await query.Execute(new GetUserEdit(id), cancellationToken)).ToActionResult(this, Ok);

    [HttpPost("users/{id}")]
    public async Task<IActionResult> Update(
        string id, [FromBody] UserAccountForm account, [FromServices] IUpdateUserAccountHandler handler, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(account);
        var command = new UpdateUserAccount(account with { Id = id }, CurrentUserId, DemoMode);
        return (await handler.Handle(command, cancellationToken)).ToFormResult(this, _ => NoContent());
    }

    [HttpPost("users/{id}/delete")]
    public async Task<IActionResult> Delete(string id, [FromServices] IDeleteUserHandler handler, CancellationToken cancellationToken) =>
        (await handler.Handle(new DeleteUser(id, CurrentUserId, DemoMode), cancellationToken)).ToActionResult(this, Ok);

    [HttpPost("new-user")]
    public async Task<IActionResult> Create([FromBody] Register user, [FromServices] ICreateUserHandler handler, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(user);
        var command = new CreateUser(user.UserName!, user.Email!, user.Password!, user.DisplayName!);
        return (await handler.Handle(command, cancellationToken)).ToFormResult(this, _ => NoContent());
    }
}
