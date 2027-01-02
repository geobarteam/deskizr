using Microsoft.Data.SqlClient;
using Microsoft.Playwright;
using Shouldly;

namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// Roadmap item P-025: the demo data management. Original: <c>TicketDesk.Web.Client/Controllers/DataManagementController.cs</c>
/// (<c>/admin/data-management/demo</c>, <c>remove-demo-data</c> and <c>create-demo-data</c>, administrators only) and
/// <c>Views/DataManagement/Demo.cshtml</c> (the header, the two actions, "Removed" or "Created" after one). The actions are GET links on the
/// original and POSTs on the port (DEV-7); the original restarts its application domain after each, the port resets in place (DEV-21). A
/// test clicks the action by its text, asserts what the page shows, and reads the state left behind with the same SQL on both. The group has a
/// start of its own, since it removes all data.
/// </summary>
[Collection(DemoDataParityGroup.Name)]
public sealed class DemoDataParityTests(DemoDataParityFixture fixture) : IAsyncLifetime
{
    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => fixture.ClosePagesAsync();

    private const string DemoPassword = "123456";

    private const string TicketsAndProjects =
        "SELECT N'project ' + ProjectName FROM dbo.Projects UNION ALL SELECT N'ticket ' + Title FROM dbo.Tickets ORDER BY 1";

    private const string UsersAndRoles =
        "SELECT u.UserName + N' ' + ISNULL(r.Name, N'-') FROM dbo.IdentityUsers u LEFT JOIN dbo.IdentityUserRoles ur ON ur.UserId = u.Id " +
        "LEFT JOIN dbo.IdentityRoles r ON r.Id = ur.RoleId ORDER BY 1";

    private const string NotificationSettings =
        "SELECT s.SubscriberId + N' ' + ISNULL(d.DestinationAddress, N'-') + N' ' + ISNULL(d.DestinationType, N'-') " +
        "FROM notifications.SubscriberPushNotificationSettings s LEFT JOIN notifications.PushNotificationDestinations d ON d.SubscriberId = s.SubscriberId ORDER BY 1";

    private static readonly string[] s_demoUsersAndRoles =
        ["admin@example.com TdAdministrators", "staff@example.com TdHelpDeskUsers", "user@example.com TdInternalUsers"];

    private ParitySelectors S => fixture.Selectors;

    /// <summary>The administrator's menu entry opens the page: its title, header and two actions, and no outcome yet.</summary>
    [Fact]
    [Trait("Item", "P-025")]
    public async Task The_demo_data_page_shows_its_header_and_its_two_actions()
    {
        var page = await AdministratorPageAsync();

        await page.Locator(S.AdminMenuToggle).ClickAsync();
        await page.Locator(S.AdminMenuLinks).GetByText("Demo Data Management", new() { Exact = true }).ClickAsync();

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "admin/data-management/demo").ToString());
        await Assertions.Expect(page).ToHaveTitleAsync(new System.Text.RegularExpressions.Regex("Manage Demo Data"));
        await Assertions.Expect(page.Locator(S.SearchManagerHeader)).ToHaveTextAsync("Manage Demo Data");
        await Assertions.Expect(page.Locator(S.SearchManagerActions)).ToHaveTextAsync(["Remove Demo Data", "Create Demo Data"]);
        await Assertions.Expect(page.Locator(S.DemoDataOutcomes)).ToHaveCountAsync(0);
    }

    /// <summary>
    /// Remove: "Removed"; no ticket and the Default project alone, the four stock roles made again, the signed-in administrator in
    /// TdAdministrators, no notification setting (<c>DemoDataManager.cs:24-36</c>, <c>DemoIdentityDataManager.cs:25-50</c>,
    /// <c>DemoPushNotificationDataManager.cs:20-32</c>); the administrator stays signed in, and the restart's demo seed sets up the staff and
    /// regular users again (<c>TicketDesk.Web.Identity/Migrations/Configuration.cs</c>). Create: "Created" alone; the NullSoft project and the
    /// 37 demo tickets, the three demo users in their roles, and a notification setting with an e-mail destination for each.
    /// </summary>
    [Fact]
    [Trait("Item", "P-025")]
    public async Task Remove_leaves_the_signed_in_administrator_and_create_sets_up_the_demo_data_again()
    {
        var page = await AdministratorPageAsync();
        await page.GotoAsync("admin/data-management/demo");

        await page.Locator(S.SearchManagerActions).GetByText("Remove Demo Data", new() { Exact = true }).ClickAsync();

        await Assertions.Expect(page.Locator(S.DemoDataOutcomes)).ToHaveTextAsync(["Removed"]);
        (await LinesAsync(TicketsAndProjects)).ShouldBe(["project Default"]);
        (await LinesAsync("SELECT Name FROM dbo.IdentityRoles ORDER BY Name")).ShouldBe(["TdAdministrators", "TdHelpDeskUsers", "TdInternalUsers", "TdPendingUsers"]);
        (await LinesAsync(UsersAndRoles)).Where(line => line.StartsWith("admin@", StringComparison.Ordinal)).ShouldBe(["admin@example.com TdAdministrators"]);
        (await LinesAsync(NotificationSettings)).ShouldBeEmpty();
        (await UsersAfterTheRestartAsync(page)).ShouldBe(s_demoUsersAndRoles);
        await Assertions.Expect(page.Locator(S.AdminMenuToggle)).ToBeVisibleAsync();

        await page.GotoAsync("admin/data-management/demo");
        await page.Locator(S.SearchManagerActions).GetByText("Create Demo Data", new() { Exact = true }).ClickAsync();

        await Assertions.Expect(page.Locator(S.DemoDataOutcomes)).ToHaveTextAsync(["Created"]);
        (await LinesAsync(TicketsAndProjects)).ShouldBe(DemoTicketsAndProjects());
        (await LinesAsync("SELECT COUNT(*) FROM dbo.Tickets t JOIN dbo.Projects p ON p.ProjectId = t.ProjectId WHERE p.ProjectName = N'Default'")).ShouldBe(["37"]);
        (await LinesAsync(UsersAndRoles)).ShouldBe(s_demoUsersAndRoles);
        (await LinesAsync(NotificationSettings)).ShouldBe(
        [
            "17f78f38-fa68-445f-90de-38896140db28 user@example.com email",
            "64165817-9cb5-472f-8bfb-6a35ca54be6a admin@example.com email",
            "72bdddfb-805a-4883-94b9-aa494f5f52dc staff@example.com email",
        ]);
    }

    /// <summary>The demo data's projects and tickets in the order of <see cref="TicketsAndProjects"/> (<c>DemoDataManager.cs:43-71</c>).</summary>
    private static string[] DemoTicketsAndProjects()
    {
        string[] suffixes = ["A", "B", "C", "D", "E", "F", "G", "H", "I", "J", "K", "L", "M", "N", "O", "P", "Q", "R"];
        return
        [
            "project Default",
            "project NullSoft",
            .. suffixes.SelectMany(suffix => new[] { "ticket Test Ticket " + suffix, "ticket Test Ticket " + suffix + "1" }),
            "ticket Test Unassigned Ticket",
        ];
    }

    /// <summary>
    /// The users once the restart's demo seed has run: the original restarts 500 ms after its answer and seeds at its next request, the
    /// port seeds before its answer (DEV-21). A request to the ticket center each second, for at most 30 seconds.
    /// </summary>
    private async Task<List<string>> UsersAfterTheRestartAsync(IPage page)
    {
        List<string> users = [];
        await Eventually.UntilAsync(
            async () =>
            {
                await page.GotoAsync("tickets");
                users = await LinesAsync(UsersAndRoles);
                return users.Count >= s_demoUsersAndRoles.Length;
            },
            TimeSpan.FromSeconds(30),
            TimeSpan.FromSeconds(1));
        return users;
    }

    private async Task<List<string>> LinesAsync(string sql)
    {
        await using var connection = new SqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await using var reader = await command.ExecuteReaderAsync();
        var lines = new List<string>();
        while (await reader.ReadAsync())
        {
            lines.Add(Convert.ToString(reader.GetValue(0), System.Globalization.CultureInfo.InvariantCulture)!);
        }

        return lines;
    }

    private async Task<IPage> AdministratorPageAsync()
    {
        var page = await fixture.NewPageAsync();
        await page.GotoAsync("user/sign-in");
        await page.Locator(S.SignInUserNameOrEmail).FillAsync("admin@example.com");
        await page.Locator(S.SignInPassword).FillAsync(DemoPassword);
        await page.Locator(S.SignInSubmit).ClickAsync();
        await Assertions.Expect(page).ToHaveURLAsync(fixture.BaseUrl.ToString());
        await Assertions.Expect(page.Locator(S.UserMenuToggle)).ToBeVisibleAsync();
        return page;
    }
}
