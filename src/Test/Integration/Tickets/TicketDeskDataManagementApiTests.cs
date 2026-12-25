using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Deskizr.Application.Users.Queries.GetUserDisplayInfo;
using Deskizr.Contracts.Tickets;
using Deskizr.Contracts.Users;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// Roadmap item P-025 on the API, through its real entry point and container on a real database the demo data was seeded into: the demo data
/// management (<c>TicketDesk.Web.Client/Controllers/DataManagementController.cs</c>), for administrators only, its actions POSTs (DEV-7),
/// and the original's restart after each done in place (DEV-21). The in-process twin of <c>DemoDataParityTests</c>, for the mutation check.
/// Each test leaves the data as its action does, and asserts only what its own action leaves.
/// </summary>
public sealed class TicketDeskDataManagementApiTests(ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskDataManagementApiTests> api)
    : IClassFixture<ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskDataManagementApiTests>>, IAsyncLifetime
{
    private const string Admin = "admin@example.com";

    private const string Remove = "/api/admin/data-management/remove-demo-data";

    private const string Create = "/api/admin/data-management/create-demo-data";

    private const string TicketsAndProjects =
        "SELECT N'project ' + ProjectName FROM dbo.Projects UNION ALL SELECT N'ticket ' + Title FROM dbo.Tickets ORDER BY 1";

    private const string UsersAndRoles =
        "SELECT u.UserName + N' ' + ISNULL(r.Name, N'-') FROM dbo.IdentityUsers u LEFT JOIN dbo.IdentityUserRoles ur ON ur.UserId = u.Id " +
        "LEFT JOIN dbo.IdentityRoles r ON r.Id = ur.RoleId ORDER BY 1";

    private const string NotificationSettings =
        "SELECT s.SubscriberId + N' ' + ISNULL(d.DestinationAddress, N'-') + N' ' + ISNULL(d.DestinationType, N'-') " +
        "FROM notifications.SubscriberPushNotificationSettings s LEFT JOIN notifications.PushNotificationDestinations d ON d.SubscriberId = s.SubscriberId ORDER BY 1";

    private const string TicketCount = "SELECT CAST(COUNT(*) AS nvarchar(10)) FROM dbo.Tickets";

    private static readonly string[] s_demoUsersAndRoles =
        ["admin@example.com TdAdministrators", "staff@example.com TdHelpDeskUsers", "user@example.com TdInternalUsers"];

    private readonly string _indexFolder = Path.Combine(Path.GetTempPath(), "Deskizr_Test_SearchIndex", "p025-" + Guid.NewGuid().ToString("N"));

    private WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program>? _host;

    private WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program> Host => _host!;

    public Task InitializeAsync()
    {
        _host = api.WithWebHostBuilder(builder => builder.UseSetting("TicketDesk:DemoModeEnabled", "true").UseSetting("TicketDesk:SearchIndexPath", _indexFolder));
        _ = _host.Server; // The start seeds the demo data and rebuilds the index from it.
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        if (_host is not null)
        {
            await _host.DisposeAsync();
        }
    }

    /// <summary>
    /// Remove: no ticket, the Default project alone, the four roles, no notification setting, the settings rows at their defaults; the
    /// signed-in administrator keeps their session and TdAdministrators; another user's session ends with the user; then the restart's
    /// demo seed (DEV-21) sets up the staff and regular users again, as the original's identity seed does at its next start.
    /// </summary>
    [Fact]
    [Trait("Item", "P-025")]
    public async Task Remove_leaves_the_administrator_the_Default_project_and_the_stock_roles_and_the_demo_seed_runs_again()
    {
        using var client = await SignedInClientAsync(Host, Admin);
        (await client.PostAsync(Create, null)).Dispose(); // The demo users, whatever an earlier test left.
        using var staff = await SignedInClientAsync(Host, "staff@example.com");

        using var removed = await client.PostAsync(Remove, null);

        removed.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await SeedDatabase.LinesAsync(api, TicketsAndProjects)).ShouldBe(["project Default"]);
        (await SeedDatabase.LinesAsync(api, "SELECT Name FROM dbo.IdentityRoles ORDER BY Name")).ShouldBe(["TdAdministrators", "TdHelpDeskUsers", "TdInternalUsers", "TdPendingUsers"]);
        (await SeedDatabase.LinesAsync(api, UsersAndRoles)).ShouldBe(s_demoUsersAndRoles);
        (await SeedDatabase.LinesAsync(api, NotificationSettings)).ShouldBeEmpty();
        (await SeedDatabase.LinesAsync(api, "SELECT ApplicationName + N' ' + ISNULL(SecuritySettingsJson, N'-') FROM dbo.ApplicationSettings")).Count.ShouldBe(1);
        (await SeedDatabase.LinesAsync(api, "SELECT ApplicationName FROM notifications.ApplicationPushNotificationSettings")).ShouldBe(["TicketDesk"]);
        using (var me = await client.GetAsync("/api/auth/me"))
        {
            me.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        using var staffMe = await staff.GetAsync("/api/auth/me");
        staffMe.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    /// <summary>Out of demo mode the restart seeds no demo user (the original's identity seed then makes only the roles): the administrator alone.</summary>
    [Fact]
    [Trait("Item", "P-025")]
    public async Task Out_of_demo_mode_remove_leaves_the_administrator_alone()
    {
        await using var normal = api.WithWebHostBuilder(builder => builder.UseSetting("TicketDesk:DemoModeEnabled", "false").UseSetting("TicketDesk:SearchIndexPath", _indexFolder + "-normal"));
        using var client = await SignedInClientAsync(normal, Admin);

        using var removed = await client.PostAsync(Remove, null);

        removed.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await SeedDatabase.LinesAsync(api, UsersAndRoles)).ShouldBe(["admin@example.com TdAdministrators"]);
    }

    /// <summary>
    /// Create: the Default and NullSoft projects and the 37 demo tickets in Default, the three demo users in their roles, and a notification
    /// setting with an e-mail destination for each of them (<c>DemoPushNotificationDataManager.cs:33-101</c>).
    /// </summary>
    [Fact]
    [Trait("Item", "P-025")]
    public async Task Create_sets_up_the_demo_tickets_users_and_notification_settings()
    {
        using var client = await SignedInClientAsync(Host, Admin);

        using var created = await client.PostAsync(Create, null);

        created.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await SeedDatabase.LinesAsync(api, TicketsAndProjects)).ShouldBe(DemoTicketsAndProjects());
        (await SeedDatabase.LinesAsync(api, "SELECT CAST(COUNT(*) AS nvarchar(10)) FROM dbo.Tickets t JOIN dbo.Projects p ON p.ProjectId = t.ProjectId WHERE p.ProjectName = N'Default'")).ShouldBe(["37"]);
        (await SeedDatabase.LinesAsync(api, UsersAndRoles)).ShouldBe(s_demoUsersAndRoles);
        (await SeedDatabase.LinesAsync(api, NotificationSettings)).ShouldBe(
        [
            "17f78f38-fa68-445f-90de-38896140db28 user@example.com email",
            "64165817-9cb5-472f-8bfb-6a35ca54be6a admin@example.com email",
            "72bdddfb-805a-4883-94b9-aa494f5f52dc staff@example.com email",
        ]);
    }

    /// <summary>The help desk and the internal users are refused both actions: administrators only (the original's <c>TdAuthorize</c>).</summary>
    [Theory]
    [Trait("Item", "P-025")]
    [InlineData("staff@example.com", Remove)]
    [InlineData("staff@example.com", Create)]
    [InlineData("user@example.com", Remove)]
    [InlineData("user@example.com", Create)]
    public async Task A_user_who_is_no_administrator_is_refused(string userName, string address)
    {
        using var admin = await SignedInClientAsync(Host, Admin);
        (await admin.PostAsync(Create, null)).Dispose();
        using var client = await SignedInClientAsync(Host, userName);

        using var response = await client.PostAsync(address, null);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await SeedDatabase.LinesAsync(api, TicketCount)).ShouldBe(["37"]);
    }

    /// <summary>
    /// An action posted from another origin is refused before it runs (DEV-7). The administrator first does the other action, so the
    /// refused one would change the ticket count had it run.
    /// </summary>
    [Theory]
    [Trait("Item", "P-025")]
    [Trait("Deviation", "DEV-7")]
    [InlineData(Remove, Create, "37")]
    [InlineData(Create, Remove, "0")]
    public async Task An_action_from_another_origin_is_refused(string address, string before, string ticketsLeft)
    {
        using var client = await SignedInClientAsync(Host, Admin);
        (await client.PostAsync(before, null)).Dispose();
        using var request = new HttpRequestMessage(HttpMethod.Post, address);
        request.Headers.Add("Origin", "https://attacker.example");

        using var refused = await client.SendAsync(request);

        refused.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await SeedDatabase.LinesAsync(api, TicketCount)).ShouldBe([ticketsLeft]);
    }

    /// <summary>
    /// An anonymous caller is refused both actions with 401, never a redirect, before they run: the API's fallback policy (P-004). The
    /// administrator first does the other action, so the refused one would change the ticket count had it run.
    /// </summary>
    [Theory]
    [Trait("Item", "P-025")]
    [InlineData(Remove, Create, "37")]
    [InlineData(Create, Remove, "0")]
    public async Task An_anonymous_caller_is_refused(string address, string before, string ticketsLeft)
    {
        using (var admin = await SignedInClientAsync(Host, Admin))
        {
            (await admin.PostAsync(before, null)).Dispose();
        }

        using var anonymous = Host.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        using var refused = await anonymous.PostAsync(address, null);

        refused.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await SeedDatabase.LinesAsync(api, TicketCount)).ShouldBe([ticketsLeft]);
    }

    /// <summary>The index is rebuilt in place after each action (DEV-21): nothing found after remove, the demo ticket again after create.</summary>
    [Fact]
    [Trait("Item", "P-025")]
    [Trait("Deviation", "DEV-21")]
    public async Task After_each_action_the_search_finds_only_the_tickets_left()
    {
        using var client = await SignedInClientAsync(Host, Admin);

        (await client.PostAsync(Remove, null)).Dispose();
        (await SearchAsync(client, "K1")).ShouldBeEmpty();

        (await client.PostAsync(Create, null)).Dispose();
        (await SearchAsync(client, "K1")).ShouldBe(["Test Ticket K1"]);
    }

    /// <summary>The user display names kept in memory are read again after remove (DEV-21), as after the original's restart.</summary>
    [Fact]
    [Trait("Item", "P-025")]
    [Trait("Deviation", "DEV-21")]
    public async Task Remove_forgets_the_display_names_of_the_users_removed()
    {
        using var client = await SignedInClientAsync(Host, Admin);
        using (var added = await client.PostAsJsonAsync("/api/admin/new-user", new Register
        {
            UserName = "morgan.diaz",
            Email = "morgan.diaz@example.org",
            Password = "Secret-12",
            ConfirmPassword = "Secret-12",
            DisplayName = "Morgan Diaz",
        }))
        {
            added.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }

        (await DisplayNamesAsync()).ShouldContain("Morgan Diaz");

        (await client.PostAsync(Remove, null)).Dispose();

        (await DisplayNamesAsync()).ShouldBe(["Admin User", "HelpDesk User", "Regular User"], ignoreOrder: true);
    }

    /// <summary>
    /// DEV-45 (security review of 2026-12-20): out of demo mode "Create Demo Data" is refused and sets up no demo user, where the original
    /// sets up the staff and regular demo users whatever the setting (<c>DataManagementController.cs:54-64</c>).
    /// </summary>
    [Fact]
    [Trait("Item", "P-025")]
    [Trait("Deviation", "DEV-45")]
    public async Task Out_of_demo_mode_create_is_refused_and_sets_up_no_demo_user()
    {
        await using var normal = api.WithWebHostBuilder(builder => builder.UseSetting("TicketDesk:DemoModeEnabled", "false").UseSetting("TicketDesk:SearchIndexPath", _indexFolder + "-normal"));
        using var client = await SignedInClientAsync(normal, Admin);
        (await client.PostAsync(Remove, null)).Dispose();

        using var created = await client.PostAsync(Create, null);

        created.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await created.Content.ReadAsStringAsync()).ShouldContain("\"detail\":\"The demo data is set up only in demo mode.\"");
        (await SeedDatabase.LinesAsync(api, UsersAndRoles)).ShouldBe(["admin@example.com TdAdministrators"]);
        (await SeedDatabase.LinesAsync(api, TicketCount)).ShouldBe(["0"]);
    }

    /// <summary>
    /// With ResetDemoDataOnStartup the original's restart sets up the demo data again (<c>DatabaseConfig.cs:60-63, 121-129</c>): after
    /// "Remove Demo Data" the demo tickets are back. Aimed at the mutation run's survivors (P-025 evidence).
    /// </summary>
    [Fact]
    [Trait("Item", "P-025")]
    [Trait("Deviation", "DEV-21")]
    public async Task With_ResetDemoDataOnStartup_remove_ends_with_the_demo_data_again()
    {
        await using var resetting = api.WithWebHostBuilder(builder => builder.UseSetting("TicketDesk:DemoModeEnabled", "true")
            .UseSetting("TicketDesk:ResetDemoDataOnStartup", "true").UseSetting("TicketDesk:SearchIndexPath", _indexFolder + "-reset"));
        using var client = await SignedInClientAsync(resetting, Admin);

        using var removed = await client.PostAsync(Remove, null);

        removed.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await SeedDatabase.LinesAsync(api, TicketsAndProjects)).ShouldBe(DemoTicketsAndProjects());
    }

    /// <summary>
    /// A demo user who has no notification setting but whose address an e-mail destination already holds gets none
    /// (<c>DemoPushNotificationDataManager.cs:35-40</c>); the others get theirs, on. Aimed at the mutation run's survivors (P-025 evidence).
    /// </summary>
    [Fact]
    [Trait("Item", "P-025")]
    public async Task Create_sets_up_no_notification_setting_for_a_demo_address_a_destination_holds()
    {
        using var client = await SignedInClientAsync(Host, Admin);
        (await client.PostAsync(Remove, null)).Dispose();
        await SeedDatabase.ExecuteAsync(api, """
            INSERT INTO notifications.SubscriberPushNotificationSettings (SubscriberId, IsEnabled) VALUES (N'someone-else', 0);
            INSERT INTO notifications.PushNotificationDestinations (SubscriberName, DestinationAddress, DestinationType, SubscriberId)
                VALUES (N'Someone Else', N'staff@example.com', N'email', N'someone-else');
            """);

        (await client.PostAsync(Create, null)).Dispose();

        (await SeedDatabase.LinesAsync(api, "SELECT SubscriberId + N' ' + CASE WHEN IsEnabled = 1 THEN N'on' ELSE N'off' END FROM notifications.SubscriberPushNotificationSettings ORDER BY 1")).ShouldBe(
        [
            "17f78f38-fa68-445f-90de-38896140db28 on",
            "64165817-9cb5-472f-8bfb-6a35ca54be6a on",
            "someone-else off",
        ]);
        (await client.PostAsync(Remove, null)).Dispose(); // No other test of the class finds the stranger's destination.
    }

    /// <summary>
    /// After "Remove Demo Data" the notification work reads its settings again, as after the original's restart (DEV-21): the signal its
    /// hosted services wait on is raised. Aimed at the mutation run's survivors (P-025 evidence).
    /// </summary>
    [Fact]
    [Trait("Item", "P-025")]
    [Trait("Deviation", "DEV-21")]
    public async Task Remove_tells_the_notification_work_to_read_its_settings_again()
    {
        using var client = await SignedInClientAsync(Host, Admin);
        var changed = Host.Services.GetRequiredService<Deskizr.Application.Tickets.Infrastructure.NotificationSettingsSignal>().Changed;

        (await client.PostAsync(Remove, null)).Dispose();

        changed.IsCancellationRequested.ShouldBeTrue();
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

    private async Task<string[]> DisplayNamesAsync()
    {
        await using var scope = Host.Services.CreateAsyncScope();
        var users = await scope.ServiceProvider.GetRequiredService<IGetUserDisplayInfoQuery>().Execute(new GetUserDisplayInfo(), CancellationToken.None);
        return users.Match(found => found.Select(user => user.DisplayName ?? "-").ToArray(), _ => []);
    }

    private static async Task<string[]> SearchAsync(HttpClient client, string term)
    {
        using var response = await client.GetAsync($"/api/search?term={term}");
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return [.. (await response.Content.ReadFromJsonAsync<SearchResultsDto>())!.Tickets.Select(ticket => ticket.Title)];
    }

    private static async Task<HttpClient> SignedInClientAsync(WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program> factory, string userName)
    {
        using var anonymous = factory.CreateClient();
        using var signIn = await anonymous.PostAsJsonAsync("/api/auth/sign-in", new SignIn { UserNameOrEmail = userName, Password = "123456" });
        signIn.EnsureSuccessStatusCode();
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", (await signIn.Content.ReadFromJsonAsync<SessionDto>())!.Token);
        return client;
    }
}
