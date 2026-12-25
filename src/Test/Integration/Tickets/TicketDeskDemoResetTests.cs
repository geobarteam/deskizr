using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>P-003 in process: ResetDemoDataOnStartup sets the demo data up again at every start.</summary>
public sealed class TicketDeskDemoResetTests(ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskDemoResetTests> api)
    : IClassFixture<ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskDemoResetTests>>
{
    [Fact]
    [Trait("Item", "P-003")]
    public async Task With_ResetDemoDataOnStartup_a_start_removes_all_data_but_the_Default_project_and_seeds_the_demo_data_again()
    {
        await SeedDatabase.StartAsync(api);
        await SeedDatabase.ExecuteAsync(api, """
            INSERT INTO Projects (ProjectName, ProjectDescription) VALUES ('Extra', 'Removed by the reset');
            INSERT INTO UserSettings (UserId, ListSettingsJson) VALUES ('someone', '{}');
            INSERT INTO ApplicationSettings (ApplicationName, ClientSettingsJson) VALUES ('TicketDesk', 'changed');
            """);
        await SeedDatabase.StartAsync(api, ("TicketDesk:ResetDemoDataOnStartup", "true"));
        await SeedDatabase.ExecuteAsync(api, """
            INSERT INTO TicketSubscribers (TicketId, SubscriberId) VALUES (1, 'someone');
            INSERT INTO TicketEventNotifications (TicketId, EventId, SubscriberId, IsNew, IsRead) VALUES (1, 1, 'someone', 1, 0);
            """);
        await SeedDatabase.StartAsync(api, ("TicketDesk:ResetDemoDataOnStartup", "true"));

        (await SeedDatabase.LinesAsync(api, "SELECT CAST(ProjectId AS varchar(10)) + '|' + ProjectName FROM Projects ORDER BY ProjectId"))
            .ShouldBe(["1|Default", "4|NullSoft"]);
        (await SeedDatabase.LinesAsync(api, """
            SELECT 'Tickets ' + CAST((SELECT COUNT(*) FROM Tickets) AS varchar(10)) + ' from ' + CAST((SELECT MIN(TicketId) FROM Tickets) AS varchar(10))
              + ' in ' + CAST((SELECT MIN(ProjectId) FROM Tickets) AS varchar(10)) + '-' + CAST((SELECT MAX(ProjectId) FROM Tickets) AS varchar(10))
              + ', events ' + CAST((SELECT COUNT(*) FROM TicketEvents) AS varchar(10)) + ', tags ' + CAST((SELECT COUNT(*) FROM TicketTags) AS varchar(10))
              + ', subscribers ' + CAST((SELECT COUNT(*) FROM TicketSubscribers) AS varchar(10))
              + ', notifications ' + CAST((SELECT COUNT(*) FROM TicketEventNotifications) AS varchar(10))
              + ', user settings ' + CAST((SELECT COUNT(*) FROM UserSettings) AS varchar(10))
              + ', settings ' + (SELECT ClientSettingsJson FROM ApplicationSettings)
              + ', users ' + CAST((SELECT COUNT(*) FROM IdentityUsers) AS varchar(10))
            """)).ShouldBe(["""Tickets 37 from 38 in 1-1, events 37, tags 74, subscribers 0, notifications 0, user settings 0, settings {"Settings":{}}, users 0"""]);
    }

    /// <summary>
    /// DEV-43 (security review, flag 10): the reset at start alone creates no demo account; the original creates them at every start
    /// (<c>App_Start/Startup.Auth.cs:81-84</c>, <c>DatabaseConfig.cs:121-129</c>), the port only in demo mode.
    /// </summary>
    [Fact]
    [Trait("Item", "P-003")]
    [Trait("Deviation", "DEV-43")]
    public async Task With_ResetDemoDataOnStartup_and_demo_mode_off_a_start_creates_no_demo_account()
    {
        await SeedDatabase.StartAsync(api, ("TicketDesk:ResetDemoDataOnStartup", "true"), ("TicketDesk:DemoModeEnabled", "false"));

        (await SeedDatabase.LinesAsync(api, """
            SELECT 'demo accounts ' + CAST(COUNT(*) AS varchar(10)) FROM IdentityUsers
            WHERE UserName IN ('admin@example.com', 'staff@example.com', 'otherstaff@example.com', 'user@example.com', 'otheruser@example.com')
            """)).ShouldBe(["demo accounts 0"]);
    }
}
