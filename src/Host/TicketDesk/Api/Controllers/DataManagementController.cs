using System.Security.Claims;
using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Handlers.RemoveAllData;
using Deskizr.Application.Tickets.Handlers.SeedTicketData;
using Deskizr.Application.Tickets.Handlers.UpdateSearchIndex;
using Deskizr.Application.Users.Handlers.RemoveUsers;
using Deskizr.Application.Users.Handlers.ResetCaches;
using Deskizr.Application.Users.Handlers.SeedUsers;
using Deskizr.Application.Users.Handlers.SetUpDemoNotificationSettings;
using Deskizr.Contracts.Tickets;
using Deskizr.Contracts.Users;
using Deskizr.Host.TicketDesk.Api.Hosting;
using LanguageExt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Deskizr.Host.TicketDesk.Api.Controllers;

/// <summary>
/// The demo data management (roadmap item P-025; the original's <c>DataManagementController</c>, for administrators): all data removed but
/// the signed-in administrator, or the demo data set up again; POSTs in place of the original's GET links (DEV-7). Each use case runs in its
/// order, as the original's action calls them, each in a scope of its own (one unit of work per use case, as the API's start runs its seeds,
/// <c>Hosting/DatabaseSeeding.cs</c>); then what the original's restart did happens in place (DEV-21): the start's seeds again, the memory
/// cache emptied and the search index rebuilt from the tickets left. Out of demo mode "Create Demo Data" is refused (DEV-45).
/// </summary>
[ApiController]
[Authorize(Policy = TicketDeskPolicies.Administrators)]
[Route("api/admin/data-management")]
public sealed class DataManagementController(IOptions<TicketDeskOptions> options) : ControllerBase
{
    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    private bool DemoMode => options.Value.DemoModeEnabled;

    private bool ResetDemoData => options.Value.ResetDemoDataOnStartup;

    /// <summary>The original's <c>RemoveDemoData</c> (<c>DataManagementController.cs:50-62</c>): the domain data and the push notifications, then the users.</summary>
    [HttpPost("remove-demo-data")]
    public async Task<IActionResult> RemoveDemoData([FromServices] IServiceScopeFactory scopes, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scopes);
        await StepAsync<IRemoveAllDataHandler>(scopes, handler => handler.Handle(new RemoveAllData(), cancellationToken), "The data could not be removed");
        var currentUserId = CurrentUserId;
        await StepAsync<IRemoveUsersHandler>(scopes, handler => handler.Handle(new RemoveUsers(currentUserId), cancellationToken), "The users could not be removed");
        await RestartInPlaceAsync(scopes, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// The original's <c>CreateDemoData</c> (<c>DataManagementController.cs:64-76</c>): the domain's demo data, the staff and regular demo
    /// users (the signed-in administrator passed, so no demo administrator is added), the demo users' notification settings.
    /// Out of demo mode it is refused with 403 and sets up nothing (DEV-45), where the original sets the demo users up whatever the setting.
    /// </summary>
    [HttpPost("create-demo-data")]
    public async Task<IActionResult> CreateDemoData([FromServices] IServiceScopeFactory scopes, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scopes);
        if (!DemoMode)
        {
            return Problem(detail: "The demo data is set up only in demo mode.", statusCode: StatusCodes.Status403Forbidden);
        }

        await StepAsync<ISeedTicketDataHandler>(scopes, handler => handler.Handle(new SeedTicketData(DemoMode: false, ResetDemoData: true), cancellationToken), "The demo data could not be set up");
        var currentUserId = CurrentUserId;
        await StepAsync<ISeedUsersHandler>(scopes, handler => handler.Handle(new SeedUsers(DemoMode: true, currentUserId), cancellationToken), "The demo users could not be set up");
        await StepAsync<ISetUpDemoNotificationSettingsHandler>(scopes, handler => handler.Handle(new SetUpDemoNotificationSettings(), cancellationToken), "The demo notification settings could not be set up");
        await RestartInPlaceAsync(scopes, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// What the original's restart (<c>HttpRuntime.UnloadAppDomain</c>) made happen, in place (DEV-21): the start's seeds as the API's start
    /// runs them (<c>Hosting/DatabaseSeeding.cs</c>), the memory cache emptied, and the search index rebuilt from every ticket.
    /// </summary>
    private async Task RestartInPlaceAsync(IServiceScopeFactory scopes, CancellationToken cancellationToken)
    {
        var demoMode = DemoMode;
        var resetDemoData = ResetDemoData;
        await StepAsync<ISeedTicketDataHandler>(scopes, handler => handler.Handle(new SeedTicketData(demoMode, resetDemoData), cancellationToken), "The domain data could not be seeded");
        await StepAsync<ISeedUsersHandler>(scopes, handler => handler.Handle(new SeedUsers(demoMode), cancellationToken), "The users could not be seeded");
        await StepAsync<IResetCachesHandler>(scopes, handler => handler.Handle(new ResetCaches(), cancellationToken), "The caches could not be reset");
        await StepAsync<IUpdateSearchIndexHandler>(scopes, handler => handler.Handle(new UpdateSearchIndex(null), cancellationToken), "The search index could not be rebuilt");
    }

    /// <summary>One use case in a scope of its own; a failure ends the action with the API's 500.</summary>
    private static async Task StepAsync<THandler>(IServiceScopeFactory scopes, Func<THandler, Task<Either<Error, Unit>>> step, string what)
        where THandler : notnull
    {
        await using var scope = scopes.CreateAsyncScope();
        (await step(scope.ServiceProvider.GetRequiredService<THandler>())).OrThrow(what);
    }
}
