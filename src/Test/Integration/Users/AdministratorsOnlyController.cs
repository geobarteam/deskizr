using Deskizr.Contracts.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Deskizr.Test.Integration.Users;

/// <summary>
/// An endpoint under the administrators' role list, added to the API only by the test that proves a role-protected endpoint answers
/// 403 (<see cref="TicketDeskAuthApiTests"/>): the API has no endpoint with a role list before the administration items.
/// </summary>
[ApiController]
[Authorize(Policy = TicketDeskPolicies.Administrators)]
[Route(Route)]
public sealed class AdministratorsOnlyController : ControllerBase
{
    public const string Route = "api/test/administrators-only";

    [HttpGet]
    public IActionResult Get() => NoContent();
}
