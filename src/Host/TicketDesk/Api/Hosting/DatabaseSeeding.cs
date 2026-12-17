using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Handlers.SeedTicketData;
using Deskizr.Application.Tickets.Queries.GetDatabaseState;
using Deskizr.Application.Users.Handlers.SeedUsers;

namespace Deskizr.Host.TicketDesk.Api.Hosting;

/// <summary>
/// The database seed at the API's start (roadmap item P-003), as the original's start seeds its database
/// (<c>TicketDesk.Web.Client/App_Start/Startup.Database.cs</c>, <c>App_Start/DatabaseConfig.cs:30-77</c>): the domain data first, then the
/// roles and demo users. <c>TicketDesk:DemoModeEnabled</c> and <c>TicketDesk:ResetDemoDataOnStartup</c> are the original's
/// <c>ticketdesk:</c> settings of the same names, off when not set.
/// </summary>
public static class DatabaseSeeding
{
    public static async Task SeedDatabaseAsync(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var demoMode = app.Configuration.GetValue<bool>("TicketDesk:DemoModeEnabled");
        var resetDemoData = app.Configuration.GetValue<bool>("TicketDesk:ResetDemoDataOnStartup");
        // The first-run setup (roadmap item P-024): while it is on and the database not ready, the start seeds nothing, as the original's
        // start then only adds its DbSetupFilter (App_Start/DatabaseConfig.cs:36-40); create-database seeds after the schema.
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var state = (await scope.ServiceProvider.GetRequiredService<IGetDatabaseStateQuery>()
                .Execute(new Contracts.Tickets.GetDatabaseState(), app.Lifetime.ApplicationStopping)).OrThrow("The database's state could not be read");
            if (state.NeedsSetup)
            {
                return;
            }
        }

        // One scope, and so one unit of work, per use case: each saves what it changed itself.
        await using (var scope = app.Services.CreateAsyncScope())
        {
            (await scope.ServiceProvider.GetRequiredService<ISeedTicketDataHandler>()
                .Handle(new Contracts.Tickets.SeedTicketData(demoMode, resetDemoData), app.Lifetime.ApplicationStopping))
                .OrThrow("The domain data could not be seeded");
        }

        await using (var scope = app.Services.CreateAsyncScope())
        {
            (await scope.ServiceProvider.GetRequiredService<ISeedUsersHandler>()
                .Handle(new Contracts.Users.SeedUsers(demoMode), app.Lifetime.ApplicationStopping))
                .OrThrow("The users could not be seeded");
        }
    }
}
