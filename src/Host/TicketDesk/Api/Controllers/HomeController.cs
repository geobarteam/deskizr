using Deskizr.Application.Home.Queries.GetHosting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Deskizr.Host.TicketDesk.Api.Controllers;

/// <summary>
/// The API of the home page (the original's <c>HomeController.Index</c>, anonymous): this action is public in the original and stays public.
/// </summary>
[ApiController]
[Authorize]
[Route("api/home")]
public sealed class HomeController(IGetHostingQuery hosting) : ControllerBase
{
    [HttpGet("hosting")]
    [AllowAnonymous]
    public async Task<IActionResult> GetHosting(CancellationToken cancellationToken) =>
        (await hosting.Execute(cancellationToken)).ToActionResult(this, dto => Ok(dto));
}
