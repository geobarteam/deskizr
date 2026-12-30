using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// P-003 in process: what a start of the API (its real entry point and container, on a database the migration runner made) writes,
/// as the original's start seeds it (<c>TicketDesk.Domain/Migrations/Configuration.cs:31-44</c>,
/// <c>TicketDesk.Web.Client/App_Start/DatabaseConfig.cs:47-75, 121-129</c>, <c>TicketDesk.Web.Identity/Migrations/Configuration.cs:40-65</c>,
/// <c>DemoIdentityDataManager.cs:52-101</c>). The parity tests compare the demo data with the original's; these pin the cases a parity
/// test cannot start: without demo mode, a second start, and the reset of the demo data at a start.
/// </summary>
public sealed class TicketDeskDatabaseSeedTests(ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskDatabaseSeedTests> api)
    : IClassFixture<ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskDatabaseSeedTests>>
{
    [Fact]
    [Trait("Item", "P-003")]
    public async Task Without_demo_mode_a_new_database_gets_the_Default_project_and_the_four_roles_only()
    {
        await SeedDatabase.StartAsync(api);
        await SeedDatabase.StartAsync(api);

        (await SeedDatabase.LinesAsync(api, "SELECT CAST(ProjectId AS varchar(10)) + '|' + ProjectName + '|' + ProjectDescription FROM Projects"))
            .ShouldBe(["1|Default|Default project"]);
        (await SeedDatabase.LinesAsync(api, "SELECT Name + '|' + DisplayName + '|' + Description + '|' + Discriminator FROM IdentityRoles ORDER BY Name"))
            .ShouldBe(
            [
                "TdAdministrators|Administrator|Can manage settings, users, and access application logs|TicketDeskRole",
                "TdHelpDeskUsers|Help Desk Staff|May be assigned tickets, have full control over all existing tickets.|TicketDeskRole",
                "TdInternalUsers|Internal User|Can submit tickets and view all existing tickets.|TicketDeskRole",
                "TdPendingUsers|Pending Approval|Users that have registered, but who's accounts have not been approved by an Administrator.|TicketDeskRole",
            ]);
        (await SeedDatabase.LinesAsync(api, """
            SELECT 'Tickets ' + CAST((SELECT COUNT(*) FROM Tickets) AS varchar(10)) + ', users ' + CAST((SELECT COUNT(*) FROM IdentityUsers) AS varchar(10))
              + ', settings ' + CAST((SELECT COUNT(*) FROM ApplicationSettings) AS varchar(10))
            """)).ShouldBe(["Tickets 0, users 0, settings 0"]);
    }
}
