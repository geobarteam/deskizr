using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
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

/// <summary>P-003 in process: demo mode, on a new database and on the start after it.</summary>
public sealed class TicketDeskDemoSeedTests(ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskDemoSeedTests> api)
    : IClassFixture<ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskDemoSeedTests>>
{
    [Fact]
    [Trait("Item", "P-003")]
    public async Task In_demo_mode_the_first_start_seeds_the_demo_data_and_a_later_start_sets_up_only_the_staff_and_regular_users_again()
    {
        await SeedDatabase.StartAsync(api, ("TicketDesk:DemoModeEnabled", "true"));
        var first = await SeedDatabase.LinesAsync(api, "SELECT Id + '|' + SecurityStamp + '|' + PasswordHash FROM IdentityUsers ORDER BY UserName");
        await SeedDatabase.ExecuteAsync(api, "UPDATE IdentityUsers SET DisplayName = 'Renamed', LockoutEnabled = 0, AccessFailedCount = 3");
        await SeedDatabase.StartAsync(api, ("TicketDesk:DemoModeEnabled", "true"));

        (await SeedDatabase.LinesAsync(api, "SELECT CAST(ProjectId AS varchar(10)) + '|' + ProjectName + '|' + ProjectDescription FROM Projects ORDER BY ProjectId"))
            .ShouldBe(["1|Default|Default project", "2|NullSoft|NullSoft Rocks"]);
        (await SeedDatabase.LinesAsync(api, """
            SELECT CAST(t.TicketId AS varchar(10)) + '|' + t.Title + '|' + t.TicketType + '|' + t.Category + '|' + t.CreatedBy + '|' + COALESCE(t.AssignedTo, '-')
              + '|' + CAST(t.TicketStatus AS varchar(10)) + '|' + CAST(t.ProjectId AS varchar(10))
              + '|' + CAST(DATEDIFF_BIG(second, '2026-01-01T12:00:00+00:00', t.CurrentStatusDate) AS varchar(20)) + '@' + CAST(DATEPART(tz, t.CurrentStatusDate) AS varchar(5))
              + '|' + CAST(DATEDIFF_BIG(second, '2026-01-01T12:00:00+00:00', t.LastUpdateDate) AS varchar(20)) + '@' + CAST(DATEPART(tz, t.LastUpdateDate) AS varchar(5))
              + '|' + e.EventDescription + '|' + e.EventBy + '|' + CAST(e.ForActivity AS varchar(10))
              + '|' + CAST(DATEDIFF_BIG(second, '2026-01-01T12:00:00+00:00', e.EventDate) AS varchar(20)) + '@' + CAST(DATEPART(tz, e.EventDate) AS varchar(5))
              + '|' + t.TagList + '|' + t.Priority + '|' + t.CurrentStatusSetBy + '|' + t.LastUpdateBy
              + '|' + t.Owner + '|' + CAST(t.IsHtml AS char(1)) + CAST(t.AffectsCustomer AS char(1)) + CAST(e.IsHtml AS char(1))
            FROM Tickets t JOIN TicketEvents e ON e.TicketId = t.TicketId
            WHERE t.TicketId IN (1, 2, 3, 13, 37) ORDER BY t.TicketId
            """)).ShouldBe(
            [
                $"1|Test Unassigned Ticket|Problem|Hardware|{User}|-|0|1|{Local(0, 0)}|{Local(0, 0)}|created the ticket|{User}|32768|{Local(0, 0)}|test,moretest|Low|{Staff}|{Staff}|{User}|000",
                $"2|Test Ticket A|Problem|Software|{User}|{Admin}|0|1|{Local(-1, 0)}|{Local(-1, 2)}|created the ticket|{User}|32768|{Local(0, 0)}|test,moretest|Low|{Staff}|{Staff}|{User}|000",
                $"3|Test Ticket B|Question|Hardware|{Admin}|{Admin}|0|1|{Local(-2, 0)}|{Local(-2, 2)}|created the ticket|{Admin}|32768|{Local(0, 0)}|test,moretest|Low|{Staff}|{Staff}|{Admin}|000",
                $"13|Test Ticket L|Question|Hardware|{Admin}|{Admin}|3|1|{Local(-12, 0)}|{Local(-12, 2)}|created the ticket|{Admin}|32768|{Local(0, 0)}|test,moretest|Low|{Staff}|{Staff}|{Admin}|000",
                $"37|Test Ticket R1|Question|Hardware|{Admin}|{Admin}|0|1|{Local(-36, 0)}|{Local(-36, 2)}|created the ticket|{Admin}|32768|{Local(0, 0)}|test,moretest|Low|{Staff}|{Staff}|{Admin}|000",
            ]);
        (await SeedDatabase.LinesAsync(api, "SELECT 'Tickets ' + CAST(COUNT(*) AS varchar(10)) + ', last ' + CAST(MAX(TicketId) AS varchar(10)) FROM Tickets"))
            .ShouldBe(["Tickets 37, last 37"]);
        (await SeedDatabase.LinesAsync(api, "SELECT STRING_AGG(REPLACE(Title, 'Test Ticket ', ''), ',') WITHIN GROUP (ORDER BY TicketId) FROM Tickets"))
            .ShouldBe(["Test Unassigned Ticket,A,B,C,D,E,F,G,H,I,J,K,L,M,N,O,P,Q,R,A1,B1,C1,D1,E1,F1,G1,H1,I1,J1,K1,L1,M1,N1,O1,P1,Q1,R1"]);
        (await SeedDatabase.LinesAsync(api, "SELECT CAST(TicketTagId AS varchar(10)) + '|' + TagName + '|' + CAST(TicketId AS varchar(10)) FROM TicketTags WHERE TicketId IN (1, 37) ORDER BY TicketTagId"))
            .ShouldBe(["1|test|1", "2|moretest|1", "73|test|37", "74|moretest|37"]);
        (await SeedDatabase.LinesAsync(api, "SELECT ApplicationName + '|' + PermissionsSettingsJson + '|' + SelectListSettingsJson + '|' + SecuritySettingsJson + '|' + ClientSettingsJson FROM ApplicationSettings"))
            .ShouldBe(["""TicketDesk|{"AllowInternalUsersToEditPriority":false,"AllowInternalUsersToEditTags":true,"AllowInternalUsersToSetAssigned":false,"AllowInternalUsersToSetOwner":false}|{"CategoryList":["Software","Hardware","Network"],"PriorityList":["High","Medium","Low"],"TicketTypesList":["Problem","Question","Request"]}|{"DefaultNewUserRoles":["TdPendingUsers"],"DefaultLogonDomain":null}|{"Settings":{}}"""]);
        (await SeedDatabase.LinesAsync(api, """
            SELECT u.UserName + '|' + u.Email + '|' + u.DisplayName + '|' + r.Name + '|' + CAST(u.LockoutEnabled AS char(1)) + '|' + CAST(u.AccessFailedCount AS varchar(10))
              + '|' + CAST(u.EmailConfirmed AS char(1)) + CAST(u.PhoneNumberConfirmed AS char(1)) + CAST(u.TwoFactorEnabled AS char(1))
            FROM IdentityUsers u JOIN IdentityUserRoles ur ON ur.UserId = u.Id JOIN IdentityRoles r ON r.Id = ur.RoleId ORDER BY u.UserName
            """)).ShouldBe(
            [
                "admin@example.com|admin@example.com|Renamed|TdAdministrators|0|3|000",
                "staff@example.com|staff@example.com|HelpDesk User|TdHelpDeskUsers|1|0|000",
                "user@example.com|user@example.com|Regular User|TdInternalUsers|1|0|000",
            ]);
        var second = await SeedDatabase.LinesAsync(api, "SELECT Id + '|' + SecurityStamp + '|' + PasswordHash FROM IdentityUsers ORDER BY UserName");
        second[0].ShouldBe(first[0]);
        second[1].ShouldNotBe(first[1]);
        second[2].ShouldNotBe(first[2]);
        second.ShouldAllBe(user => new PasswordHasher<object>().VerifyHashedPassword(new object(), user.Split('|', StringSplitOptions.None)[2], "123456") != PasswordVerificationResult.Failed);
        second.Select(user => user.Split('|', StringSplitOptions.None)[1]).ShouldAllBe(stamp => stamp.Length == 36 && stamp[8] == '-' && stamp[13] == '-');
    }

    private const string User = "17f78f38-fa68-445f-90de-38896140db28";
    private const string Admin = "64165817-9cb5-472f-8bfb-6a35ca54be6a";
    private const string Staff = "72bdddfb-805a-4883-94b9-aa494f5f52dc";

    /// <summary>
    /// A date of the seed as the query reads it: the seconds from the fake clock's time (2026-01-01 12:00 UTC), moved by days and
    /// hours, and the offset in minutes, the server's local one at that time.
    /// </summary>
    private string Local(int days, int hours) =>
        $"{(days * 86_400) + (hours * 3_600)}@{(int)TimeZoneInfo.Local.GetUtcOffset(api.Clock.Now).TotalMinutes}";
}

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
}

/// <summary>What the seed tests share: a start of the API with settings, and SQL on the test class's database.</summary>
internal static class SeedDatabase
{
    /// <summary>Starts the API once on the test class's database with <paramref name="settings"/>, and stops it.</summary>
    public static async Task StartAsync<TTestClass>(ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TTestClass> api, params (string Key, string Value)[] settings)
        where TTestClass : class
    {
        await using var started = api.WithWebHostBuilder(builder =>
        {
            foreach (var (key, value) in settings)
            {
                builder.UseSetting(key, value);
            }
        });
        _ = started.Server;
    }

    public static async Task<List<string>> LinesAsync<TTestClass>(ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TTestClass> api, string sql)
        where TTestClass : class
    {
        await using var connection = new SqlConnection(api.ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();
        var lines = new List<string>();
        while (await reader.ReadAsync())
        {
            lines.Add(reader.GetString(0));
        }

        return lines;
    }

    public static async Task ExecuteAsync<TTestClass>(ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TTestClass> api, string sql)
        where TTestClass : class
    {
        await using var connection = new SqlConnection(api.ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
