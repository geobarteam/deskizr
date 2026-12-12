using System.Security.Claims;
using Deskizr.Application.Users.Handlers.RegisterUser;
using Deskizr.Application.Users.Handlers.SignIn;
using Deskizr.Application.Users.Handlers.SignOutSession;
using Deskizr.Contracts.Users;
using Deskizr.Host.TicketDesk.Api.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Deskizr.Host.TicketDesk.Api.Controllers;

/// <summary>
/// Sign-in, sign-out and who is signed in (roadmap item P-004; the original's <c>UserController.SignIn</c> and <c>SignOut</c>, and
/// the layout's <c>User.Identity</c>). The session is the architecture rule's: the API's cookie, and the token returned beside it.
/// </summary>
[ApiController]
[Authorize]
[Route("api/auth")]
public sealed class AuthController(ISignInHandler signIn, ISignOutSessionHandler signOut) : ControllerBase
{
    /// <summary>Public: the sign-in page's form.</summary>
    [HttpPost("sign-in")]
    [AllowAnonymous]
    public async Task<IActionResult> SignIn([FromBody] SignIn command, CancellationToken cancellationToken) =>
        (await signIn.Handle(command, cancellationToken)).ToActionResult(this, session =>
        {
            Response.AppendSessionCookie(session.Token, session.Persistent, session.Expires);
            return Ok(session);
        });

    /// <summary>
    /// Public: the register page's form (roadmap item P-006, <c>UserController.cs:68-112</c>). A form the rules refuse answers 400 with
    /// each field's message before the action, as the original's <c>ModelState</c> check comes first; a taken user name or e-mail address
    /// answers 400 with each message; registration off answers 403 (DEV-9). The new user is signed in for the browser session.
    /// </summary>
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register(
        [FromBody] Register form, [FromServices] IRegisterUserHandler handler, [FromServices] IConfiguration configuration, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(form);
        var command = new RegisterUser(form.UserName!, form.Email!, form.Password!, form.DisplayName!, RegisterEnabled(configuration));
        return (await handler.Handle(command, cancellationToken)).ToFormResult(this, session =>
        {
            Response.AppendSessionCookie(session.Token, session.Persistent, session.Expires);
            return Ok(session);
        });
    }

    /// <summary>
    /// Public: the sign-in page shows the demo users when the API runs in demo mode (<c>UserController.cs:119</c>), and it and the layout
    /// link to the register page while registration is on (the original's <c>ticketdesk:RegisterEnabled</c>).
    /// </summary>
    [HttpGet("sign-in-options")]
    [AllowAnonymous]
    public IActionResult SignInOptions([FromServices] IConfiguration configuration) =>
        Ok(new SignInOptionsDto(configuration.GetValue<bool>("TicketDesk:DemoModeEnabled"), RegisterEnabled(configuration)));

    private static bool RegisterEnabled(IConfiguration configuration) => configuration.GetValue<bool>("TicketDesk:RegisterEnabled");

    [HttpPost("sign-out")]
    public async Task<IActionResult> SignOut(CancellationToken cancellationToken)
    {
        await signOut.Handle(new SignOutSession(Request.SessionToken()!), cancellationToken);
        Response.DeleteSessionCookie();
        return NoContent();
    }

    [HttpGet("me")]
    public IActionResult Me() => Ok(new CurrentUserDto(
        User.FindFirstValue(ClaimTypes.Name)!,
        User.FindFirstValue(ClaimTypes.GivenName)!,
        [.. User.FindAll(ClaimTypes.Role).Select(role => role.Value)]));
}
