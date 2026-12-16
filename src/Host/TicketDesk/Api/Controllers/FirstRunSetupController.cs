using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Handlers.CreateDatabase;
using Deskizr.Application.Tickets.Handlers.EnsurePushNotificationSettings;
using Deskizr.Application.Tickets.Handlers.SeedTicketData;
using Deskizr.Application.Tickets.Handlers.UpdateSearchIndex;
using Deskizr.Application.Tickets.Queries.GetDatabaseState;
using Deskizr.Application.Users.Handlers.SeedUsers;
using Deskizr.Application.Users.Handlers.SetUpAdministrator;
using Deskizr.Contracts.Tickets;
using Deskizr.Contracts.Users;
using LanguageExt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Deskizr.Host.TicketDesk.Api.Controllers;

/// <summary>
/// The first-run setup (roadmap item P-024; the original's <c>FirstRunSetupController</c>, anonymous as it is): the database's state, and
/// create-database, a JSON request under the origin check (DEV-7), refused once the database is ready (DEV-20) and with the setup off. Its
/// upgrade actions are not ported (the legacy database's Drop).
/// </summary>
[ApiController]
[AllowAnonymous]
[Route("api/first-run-setup")]
public sealed class FirstRunSetupController : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> State([FromServices] IGetDatabaseStateQuery query, CancellationToken cancellationToken) =>
        (await query.Execute(new GetDatabaseState(), cancellationToken)).ToActionResult(this, Ok);

    /// <summary>
    /// The original's <c>CreateDatabase</c>, each step its own use case in its order (<c>FirstRunSetupController.cs:168-240</c>): the
    /// schema; its seed, as the original's migrations and identity initializer seed a new database (the Default project and the settings, the
    /// roles, and the demo data in demo mode); the administrator; the push notification settings (<c>Startup.ConfigurePushNotifications</c>);
    /// the search index from every ticket (<c>UpdateSearchIndex</c>).
    /// </summary>
    [HttpPost("create-database")]
    public async Task<IActionResult> CreateDatabase(
        CreateDatabase form,
        [FromServices] ICreateDatabaseHandler createDatabase,
        [FromServices] ISeedTicketDataHandler seedTicketData,
        [FromServices] ISeedUsersHandler seedUsers,
        [FromServices] ISetUpAdministratorHandler setUpAdministrator,
        [FromServices] IEnsurePushNotificationSettingsHandler pushNotificationSettings,
        [FromServices] IUpdateSearchIndexHandler searchIndex,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(form);
        var created = await createDatabase.Handle(form, cancellationToken);
        if (created.IsLeft)
        {
            return created.ToActionResult(this, _ => NoContent());
        }

        var demo = created.OrThrow("The database could not be created");
        (await seedTicketData.Handle(new SeedTicketData(demo.DemoMode, demo.ResetDemoData), cancellationToken)).OrThrow("The domain data could not be seeded");
        (await seedUsers.Handle(new SeedUsers(demo.DemoMode), cancellationToken)).OrThrow("The users could not be seeded");
        (await setUpAdministrator.Handle(new SetUpAdministrator(form.Email, form.Password, form.DisplayName), cancellationToken)).OrThrow("The administrator could not be set up");
        (await pushNotificationSettings.Handle(new EnsurePushNotificationSettings(), cancellationToken)).OrThrow("The push notification settings could not be stored");
        (await searchIndex.Handle(new UpdateSearchIndex(null), cancellationToken)).OrThrow("The search index could not be built");
        return NoContent();
    }
}
