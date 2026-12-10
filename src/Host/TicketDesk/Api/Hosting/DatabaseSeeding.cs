using Deskizr.Application.Tickets.Handlers.SeedTicketData;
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
        await using var scope = app.Services.CreateAsyncScope();
        var tickets = await scope.ServiceProvider.GetRequiredService<ISeedTicketDataHandler>()
            .Handle(new Contracts.Tickets.SeedTicketData(demoMode, resetDemoData), app.Lifetime.ApplicationStopping);
        ThrowOnError(tickets, "The domain data could not be seeded");
        var users = await scope.ServiceProvider.GetRequiredService<ISeedUsersHandler>()
            .Handle(new Contracts.Users.SeedUsers(demoMode), app.Lifetime.ApplicationStopping);
        ThrowOnError(users, "The users could not be seeded");
    }

    private static void ThrowOnError(LanguageExt.Either<Application.Shared.Domain.Error, LanguageExt.Unit> result, string what)
    {
        if (result.IsLeft)
        {
            throw new InvalidOperationException($"{what}: {string.Join("; ", result.LeftToSeq().Map(error => error.Message))}");
        }
    }
}
