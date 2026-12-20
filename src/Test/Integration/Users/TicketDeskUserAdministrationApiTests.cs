using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Deskizr.Contracts.Users;
using Deskizr.Test.Integration.Tickets;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Shouldly;

namespace Deskizr.Test.Integration.Users;

/// <summary>
/// Roadmap item P-020 on the API, through its real entry point and container on a real database the demo data was seeded into: the user
/// administration (<c>TicketDesk.Web.Client/Controllers/UserAdministrationController.cs</c>), for administrators only, its posts JSON
/// requests (DEV-7). The in-process twin of <c>UserAdministrationParityTests</c> and <c>UserAdministrationOutOfDemoParityTests</c>, for
/// the mutation check. Every test starts from the demo users; the saves run out of demo mode unless a test says otherwise.
/// </summary>
public sealed class TicketDeskUserAdministrationApiTests(ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskUserAdministrationApiTests> api)
    : IClassFixture<ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskUserAdministrationApiTests>>, IAsyncLifetime
{
    private const string Admin = "admin@example.com";
    private const string AdminId = "64165817-9cb5-472f-8bfb-6a35ca54be6a";
    private const string StaffId = "72bdddfb-805a-4883-94b9-aa494f5f52dc";
    private const string UserId = "17f78f38-fa68-445f-90de-38896140db28";

    private const string RestoreSql = """
        DECLARE @keep TABLE (Id nvarchar(128), UserName nvarchar(256), DisplayName nvarchar(100), RoleName nvarchar(256));
        INSERT INTO @keep VALUES
            (N'64165817-9cb5-472f-8bfb-6a35ca54be6a', N'admin@example.com', N'Admin User', N'TdAdministrators'),
            (N'72bdddfb-805a-4883-94b9-aa494f5f52dc', N'staff@example.com', N'HelpDesk User', N'TdHelpDeskUsers'),
            (N'17f78f38-fa68-445f-90de-38896140db28', N'user@example.com', N'Regular User', N'TdInternalUsers');
        DELETE FROM notifications.PushNotificationDestinations WHERE SubscriberId NOT IN (SELECT Id FROM @keep);
        DELETE FROM notifications.SubscriberPushNotificationSettings WHERE SubscriberId NOT IN (SELECT Id FROM @keep);
        DELETE FROM dbo.IdentityUsers WHERE Id NOT IN (SELECT Id FROM @keep);
        UPDATE u SET UserName = k.UserName, Email = k.UserName, DisplayName = k.DisplayName, LockoutEndDateUtc = NULL, LockoutEnabled = 1, AccessFailedCount = 0
            FROM dbo.IdentityUsers u JOIN @keep k ON k.Id = u.Id;
        DELETE FROM dbo.IdentityUserRoles WHERE UserId IN (SELECT Id FROM @keep);
        INSERT INTO dbo.IdentityUserRoles (UserId, RoleId) SELECT k.Id, r.Id FROM @keep k JOIN dbo.IdentityRoles r ON r.Name = k.RoleName;
        UPDATE dbo.ApplicationSettings SET SecuritySettingsJson = N'{"DefaultNewUserRoles":["TdPendingUsers"],"DefaultLogonDomain":null}';
        """;

    private WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program>? _demoHost;

    private WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program>? _host;

    public async Task InitializeAsync()
    {
        // The locks are compared with the database's own clock (GETUTCDATE) in these tests.
        api.Clock.Now = DateTimeOffset.UtcNow;
        _demoHost = api.WithWebHostBuilder(builder => builder.UseSetting("TicketDesk:DemoModeEnabled", "true"));
        _ = _demoHost.Server; // The start seeds the demo data: the settings, the roles and the demo users.
        _host = api.WithWebHostBuilder(builder => builder.UseSetting("TicketDesk:DemoModeEnabled", "false"));
        await SeedDatabase.ExecuteAsync(api, RestoreSql);
    }

    public async Task DisposeAsync()
    {
        await SeedDatabase.ExecuteAsync(api, RestoreSql);
        if (_host is not null)
        {
            await _host.DisposeAsync();
        }

        if (_demoHost is not null)
        {
            await _demoHost.DisposeAsync();
        }
    }

    [Fact]
    [Trait("Item", "P-020")]
    public async Task The_list_gives_each_user_by_display_name_with_role_names_and_lock()
    {
        using var client = await SignedInClientAsync(_host!, Admin);
        await SeedDatabase.ExecuteAsync(api, $"""
            UPDATE dbo.IdentityUsers SET LockoutEndDateUtc = DATEADD(MINUTE, 3, GETUTCDATE()) WHERE Id = N'{StaffId}';
            UPDATE dbo.IdentityUsers SET LockoutEndDateUtc = DATEADD(MINUTE, -3, GETUTCDATE()) WHERE Id = N'{UserId}';
            """);

        var list = await client.GetFromJsonAsync<UserListDto>("/api/admin/users?page=1");

        list!.Page.ShouldBe(1);
        list.PageCount.ShouldBe(1);
        list.Users.Select(user => $"{user.Id}|{user.DisplayName}|{user.UserName}|{string.Join(",", user.Roles)}|{user.IsLocked}").ShouldBe([
            $"{AdminId}|Admin User|admin@example.com|Administrator|False",
            $"{StaffId}|HelpDesk User|staff@example.com|Help Desk Staff|True",
            $"{UserId}|Regular User|user@example.com|Internal User|False"]);
    }

    [Fact]
    [Trait("Item", "P-020")]
    public async Task The_list_counts_a_lock_without_end_as_held_and_the_largest_date_as_not()
    {
        using var client = await SignedInClientAsync(_host!, Admin);
        await SeedDatabase.ExecuteAsync(api, $"""
            UPDATE dbo.IdentityUsers SET LockoutEndDateUtc = '9999-12-31T23:59:59.997' WHERE Id = N'{StaffId}';
            """);

        var list = await client.GetFromJsonAsync<UserListDto>("/api/admin/users?page=1");

        list!.Users.Single(user => user.Id == StaffId).IsLocked.ShouldBeTrue();
    }

    [Fact]
    [Trait("Item", "P-020")]
    public async Task The_list_gives_25_users_a_page()
    {
        using var client = await SignedInClientAsync(_host!, Admin);
        await SeedDatabase.ExecuteAsync(api, """
            INSERT INTO dbo.IdentityUsers (Id, UserName, Email, DisplayName, EmailConfirmed, PhoneNumberConfirmed, TwoFactorEnabled, LockoutEnabled, AccessFailedCount)
            SELECT CONCAT(N'paged-', n), CONCAT(N'paged', n), CONCAT(N'paged', n, N'@example.org'), CONCAT(N'Zed ', FORMAT(n, '00')), 0, 0, 0, 1, 0
            FROM (SELECT TOP (27) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n FROM sys.objects) numbers;
            """);

        var list = await client.GetFromJsonAsync<UserListDto>("/api/admin/users?page=2");

        list!.Page.ShouldBe(2);
        list.PageCount.ShouldBe(2);
        list.Users.Select(user => user.DisplayName).ShouldBe(["Zed 23", "Zed 24", "Zed 25", "Zed 26", "Zed 27"]);
        list.Users[0].Roles.ShouldBeEmpty();
    }

    /// <summary>Exactly one page's worth of users is one page (the original's paged list rounds up, never past a full page).</summary>
    [Fact]
    [Trait("Item", "P-020")]
    public async Task The_list_of_exactly_25_users_is_one_page()
    {
        using var client = await SignedInClientAsync(_host!, Admin);
        await SeedDatabase.ExecuteAsync(api, """
            INSERT INTO dbo.IdentityUsers (Id, UserName, Email, DisplayName, EmailConfirmed, PhoneNumberConfirmed, TwoFactorEnabled, LockoutEnabled, AccessFailedCount)
            SELECT CONCAT(N'paged-', n), CONCAT(N'paged', n), CONCAT(N'paged', n, N'@example.org'), CONCAT(N'Zed ', FORMAT(n, '00')), 0, 0, 0, 1, 0
            FROM (SELECT TOP (22) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n FROM sys.objects) numbers;
            """);

        var list = await client.GetFromJsonAsync<UserListDto>("/api/admin/users?page=1");

        list!.Users.Length.ShouldBe(25);
        list.PageCount.ShouldBe(1);
    }

    /// <summary>
    /// The edit page of a user with several roles ticks each of them, and offers every role, both in the order of the role table's key
    /// (the original's <c>RoleManager.Roles</c>).
    /// </summary>
    [Fact]
    [Trait("Item", "P-020")]
    public async Task The_edit_page_gives_a_users_roles_and_every_role_in_the_order_of_the_role_tables_key()
    {
        using var client = await SignedInClientAsync(_host!, Admin);
        await SeedDatabase.ExecuteAsync(api, $"""
            INSERT INTO dbo.IdentityUserRoles (UserId, RoleId) SELECT N'{StaffId}', Id FROM dbo.IdentityRoles WHERE Name = N'TdInternalUsers';
            """);
        var everyRole = await SeedDatabase.LinesAsync(api, "SELECT Name FROM dbo.IdentityRoles ORDER BY Id;");
        var staffRoles = await SeedDatabase.LinesAsync(api, "SELECT Name FROM dbo.IdentityRoles WHERE Name IN (N'TdHelpDeskUsers', N'TdInternalUsers') ORDER BY Id;");

        var page = await client.GetFromJsonAsync<UserEditDto>($"/api/admin/users/{StaffId}");

        page!.Roles.Select(role => role.Name).ShouldBe(everyRole);
        page.Account!.Roles.ShouldBe(staffRoles);
    }

    [Fact]
    [Trait("Item", "P-020")]
    public async Task The_list_gives_a_users_roles_in_the_order_of_the_role_tables_key()
    {
        using var client = await SignedInClientAsync(_host!, Admin);
        await SeedDatabase.ExecuteAsync(api, $"""
            INSERT INTO dbo.IdentityUserRoles (UserId, RoleId) SELECT N'{StaffId}', Id FROM dbo.IdentityRoles WHERE Name <> N'TdHelpDeskUsers';
            """);
        var expected = await SeedDatabase.LinesAsync(api, "SELECT DisplayName FROM dbo.IdentityRoles ORDER BY Id;");

        var list = await client.GetFromJsonAsync<UserListDto>("/api/admin/users?page=1");

        list!.Users.Single(user => user.Id == StaffId).Roles.ShouldBe(expected);
    }

    [Fact]
    [Trait("Item", "P-020")]
    public async Task The_list_refuses_a_page_before_the_first()
    {
        using var client = await SignedInClientAsync(_host!, Admin);

        using var response = await client.GetAsync("/api/admin/users?page=0");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<ProblemDetails>())!.Title.ShouldBe("The page must be 1 or more.");
    }

    [Fact]
    [Trait("Item", "P-020")]
    public async Task A_new_user_whose_default_role_does_not_exist_fails_and_is_not_stored()
    {
        using var client = await SignedInClientAsync(_host!, Admin);
        await SeedDatabase.ExecuteAsync(api, """UPDATE dbo.ApplicationSettings SET SecuritySettingsJson = N'{"DefaultNewUserRoles":["NoSuchRole"]}';""");

        using var response = await client.PostAsJsonAsync("/api/admin/new-user", NewUser("morgan.diaz", "morgan.diaz@example.org"));

        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        (await SeedDatabase.LinesAsync(api, "SELECT CAST(COUNT(*) AS nvarchar(10)) FROM dbo.IdentityUsers;")).ShouldBe(["3"]);
    }

    [Fact]
    [Trait("Item", "P-020")]
    public async Task The_edit_page_gives_the_account_and_every_role()
    {
        using var client = await SignedInClientAsync(_host!, Admin);

        var page = await client.GetFromJsonAsync<UserEditDto>($"/api/admin/users/{StaffId}");

        page!.Account.ShouldNotBeNull();
        page.Account.Id.ShouldBe(StaffId);
        page.Account.UserName.ShouldBe("staff@example.com");
        page.Account.Email.ShouldBe("staff@example.com");
        page.Account.DisplayName.ShouldBe("HelpDesk User");
        page.Account.IsLocked.ShouldBeFalse();
        page.Account.IsDisabled.ShouldBeFalse();
        page.Account.Roles.ShouldBe(["TdHelpDeskUsers"]);
        page.LockoutEndUtc.ShouldBeNull();
        page.Roles.Select(role => $"{role.Name}|{role.DisplayName}").Order(StringComparer.Ordinal).ShouldBe([
            "TdAdministrators|Administrator", "TdHelpDeskUsers|Help Desk Staff", "TdInternalUsers|Internal User", "TdPendingUsers|Pending Approval"]);
    }

    [Fact]
    [Trait("Item", "P-020")]
    public async Task The_edit_page_of_a_user_who_does_not_exist_has_no_account()
    {
        using var client = await SignedInClientAsync(_host!, Admin);

        var page = await client.GetFromJsonAsync<UserEditDto>("/api/admin/users/no-such-user");

        page!.Account.ShouldBeNull();
    }

    [Fact]
    [Trait("Item", "P-020")]
    public async Task A_save_changes_the_account_locks_it_and_replaces_the_pending_role()
    {
        using var client = await SignedInClientAsync(_host!, Admin);
        await SeedDatabase.ExecuteAsync(api, $"""
            DELETE FROM dbo.IdentityUserRoles WHERE UserId = N'{UserId}';
            INSERT INTO dbo.IdentityUserRoles (UserId, RoleId) SELECT N'{UserId}', Id FROM dbo.IdentityRoles WHERE Name = N'TdPendingUsers';
            """);

        using var response = await client.PostAsJsonAsync($"/api/admin/users/{UserId}", new UserAccountForm
        {
            Id = UserId,
            UserName = "morgan.d",
            Email = "m.diaz@example.org",
            DisplayName = "Morgan D. Diaz",
            IsLocked = true,
            Roles = ["TdPendingUsers", "TdHelpDeskUsers"],
        });

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await SeedDatabase.LinesAsync(api, $"""
            SELECT UserName + N'|' + Email + N'|' + DisplayName + N'|'
                + CASE WHEN LockoutEndDateUtc > DATEADD(MINUTE, 4, GETUTCDATE()) AND LockoutEndDateUtc < DATEADD(MINUTE, 6, GETUTCDATE()) THEN N'locked 5 minutes' ELSE N'other' END
            FROM dbo.IdentityUsers WHERE Id = N'{UserId}';
            """)).ShouldBe(["morgan.d|m.diaz@example.org|Morgan D. Diaz|locked 5 minutes"]);
        (await RoleNamesAsync(UserId)).ShouldBe(["TdHelpDeskUsers"]);
    }

    [Fact]
    [Trait("Item", "P-020")]
    public async Task A_save_with_only_the_pending_role_keeps_it()
    {
        using var client = await SignedInClientAsync(_host!, Admin);

        using var response = await client.PostAsJsonAsync($"/api/admin/users/{UserId}", Account(UserId, "user@example.com", "Regular User", ["TdPendingUsers"]));

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await RoleNamesAsync(UserId)).ShouldBe(["TdPendingUsers"]);
    }

    [Fact]
    [Trait("Item", "P-020")]
    public async Task A_save_that_disables_the_account_locks_it_until_the_end_of_time()
    {
        using var client = await SignedInClientAsync(_host!, Admin);

        using var response = await client.PostAsJsonAsync($"/api/admin/users/{UserId}", Account(UserId, "user@example.com", "Regular User", ["TdInternalUsers"]) with { IsDisabled = true });

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await SeedDatabase.LinesAsync(api, $"SELECT CONVERT(nvarchar(30), LockoutEndDateUtc, 126) FROM dbo.IdentityUsers WHERE Id = N'{UserId}';"))
            .ShouldBe(["9999-12-31T23:59:59.997"]);
    }

    [Fact]
    [Trait("Item", "P-020")]
    public async Task A_save_that_unlocks_the_account_clears_the_lock()
    {
        using var client = await SignedInClientAsync(_host!, Admin);
        await SeedDatabase.ExecuteAsync(api, $"UPDATE dbo.IdentityUsers SET LockoutEndDateUtc = DATEADD(MINUTE, 3, GETUTCDATE()) WHERE Id = N'{UserId}';");

        using var response = await client.PostAsJsonAsync($"/api/admin/users/{UserId}", Account(UserId, "user@example.com", "Regular User", ["TdInternalUsers"]));

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await SeedDatabase.LinesAsync(api, $"SELECT COALESCE(CONVERT(nvarchar(30), LockoutEndDateUtc, 126), N'none') FROM dbo.IdentityUsers WHERE Id = N'{UserId}';"))
            .ShouldBe(["none"]);
    }

    [Fact]
    [Trait("Item", "P-020")]
    public async Task A_save_that_leaves_a_held_lock_as_it_was_keeps_its_end()
    {
        using var client = await SignedInClientAsync(_host!, Admin);
        await SeedDatabase.ExecuteAsync(api, $"UPDATE dbo.IdentityUsers SET LockoutEndDateUtc = '2099-01-01T00:00:00' WHERE Id = N'{UserId}';");

        using var response = await client.PostAsJsonAsync($"/api/admin/users/{UserId}", Account(UserId, "user@example.com", "Regular User", ["TdInternalUsers"]) with { IsLocked = true });

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await SeedDatabase.LinesAsync(api, $"SELECT CONVERT(nvarchar(30), LockoutEndDateUtc, 126) FROM dbo.IdentityUsers WHERE Id = N'{UserId}';"))
            .ShouldBe(["2099-01-01T00:00:00"]);
    }

    [Fact]
    [Trait("Item", "P-020")]
    public async Task A_lock_on_an_account_without_lockout_is_refused()
    {
        using var client = await SignedInClientAsync(_host!, Admin);
        await SeedDatabase.ExecuteAsync(api, $"UPDATE dbo.IdentityUsers SET LockoutEnabled = 0 WHERE Id = N'{UserId}';");

        using var response = await client.PostAsJsonAsync($"/api/admin/users/{UserId}", Account(UserId, "user@example.com", "Changed", ["TdInternalUsers"]) with { IsLocked = true });

        (await RefusalAsync(response)).ShouldBe(["Lockout is not enabled for this user."]);
        (await SeedDatabase.LinesAsync(api, $"SELECT DisplayName FROM dbo.IdentityUsers WHERE Id = N'{UserId}';")).ShouldBe(["Regular User"]);
    }

    [Fact]
    [Trait("Item", "P-020")]
    public async Task A_save_with_a_taken_name_and_email_is_refused_and_the_lock_stays_changed()
    {
        using var client = await SignedInClientAsync(_host!, Admin);

        using var response = await client.PostAsJsonAsync($"/api/admin/users/{UserId}", Account(UserId, "STAFF@example.com", "Changed", ["TdAdministrators"]) with
        {
            Email = "staff@example.com",
            IsLocked = true,
        });

        (await RefusalAsync(response)).ShouldBe(["Name STAFF@example.com is already taken.", "Email 'staff@example.com' is already taken."]);
        (await SeedDatabase.LinesAsync(api, $"""
            SELECT UserName + N'|' + DisplayName + N'|' + CASE WHEN LockoutEndDateUtc > GETUTCDATE() THEN N'locked' ELSE N'not locked' END
            FROM dbo.IdentityUsers WHERE Id = N'{UserId}';
            """)).ShouldBe(["user@example.com|Regular User|locked"]);
        (await RoleNamesAsync(UserId)).ShouldBe(["TdInternalUsers"]);
    }

    [Fact]
    [Trait("Item", "P-020")]
    public async Task A_save_with_an_empty_display_name_is_refused_with_the_fields_message()
    {
        using var client = await SignedInClientAsync(_host!, Admin);

        using var response = await client.PostAsJsonAsync($"/api/admin/users/{UserId}", Account(UserId, "user@example.com", string.Empty, ["TdInternalUsers"]));

        (await RefusalAsync(response)).ShouldBe(["The Display Name field is required."]);
    }

    [Fact]
    [Trait("Item", "P-020")]
    public async Task In_demo_mode_a_demo_users_account_is_refused()
    {
        using var client = await SignedInClientAsync(_demoHost!, Admin);

        using var response = await client.PostAsJsonAsync($"/api/admin/users/{StaffId}", Account(StaffId, "staff@example.com", "Changed", ["TdHelpDeskUsers"]) with
        {
            Email = "STAFF@EXAMPLE.COM",
            IsLocked = true,
        });

        (await RefusalAsync(response)).ShouldBe(["Unable to change profile details for demo user."]);
        (await SeedDatabase.LinesAsync(api, $"SELECT DisplayName + N'|' + COALESCE(CONVERT(nvarchar(30), LockoutEndDateUtc, 126), N'none') FROM dbo.IdentityUsers WHERE Id = N'{StaffId}';"))
            .ShouldBe(["HelpDesk User|none"]);
    }

    /// <summary>
    /// DEV-46 (security review of 2026-12-20): in demo mode a demo account is not changed, also to an address outside the demo domain, where
    /// the original refuses only a new address that ends in <c>@example.com</c> (<c>UserAdministrationController.cs:104-172</c>).
    /// </summary>
    [Fact]
    [Trait("Item", "P-020")]
    [Trait("Deviation", "DEV-46")]
    public async Task In_demo_mode_a_demo_account_moved_to_another_address_is_refused()
    {
        using var client = await SignedInClientAsync(_demoHost!, Admin);

        using var response = await client.PostAsJsonAsync($"/api/admin/users/{StaffId}", Account(StaffId, "staff@example.com", "Changed", ["TdHelpDeskUsers"]) with { Email = "staff@example.org" });

        (await RefusalAsync(response)).ShouldBe(["Unable to change profile details for demo user."]);
        (await SeedDatabase.LinesAsync(api, $"SELECT DisplayName + N'|' + Email FROM dbo.IdentityUsers WHERE Id = N'{StaffId}';")).ShouldBe(["HelpDesk User|staff@example.com"]);
    }

    /// <summary>In demo mode another user than a demo account is still saved under the original's rules.</summary>
    [Fact]
    [Trait("Item", "P-020")]
    [Trait("Deviation", "DEV-46")]
    public async Task In_demo_mode_an_account_that_is_no_demo_account_is_saved()
    {
        using var client = await SignedInClientAsync(_demoHost!, Admin);
        await SeedDatabase.ExecuteAsync(api, """
            INSERT INTO dbo.IdentityUsers (Id, UserName, Email, DisplayName, EmailConfirmed, PhoneNumberConfirmed, TwoFactorEnabled, LockoutEnabled, AccessFailedCount)
            VALUES (N'not-demo', N'morgan.diaz', N'morgan.diaz@example.org', N'Morgan Diaz', 0, 0, 0, 1, 0);
            """);

        using var response = await client.PostAsJsonAsync("/api/admin/users/not-demo", Account("not-demo", "morgan.diaz", "Morgan D.", ["TdInternalUsers"]) with { Email = "morgan.diaz@example.org" });

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await SeedDatabase.LinesAsync(api, "SELECT DisplayName FROM dbo.IdentityUsers WHERE Id = N'not-demo';")).ShouldBe(["Morgan D."]);
    }

    /// <summary>DEV-46 holds in demo mode only: out of it a demo account is deleted, as on the original.</summary>
    [Fact]
    [Trait("Item", "P-020")]
    [Trait("Deviation", "DEV-46")]
    public async Task Out_of_demo_mode_a_demo_account_is_deleted()
    {
        using var client = await SignedInClientAsync(_host!, Admin);
        try
        {
            using var response = await client.PostAsync($"/api/admin/users/{StaffId}/delete", null);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            (await SeedDatabase.LinesAsync(api, $"SELECT UserName FROM dbo.IdentityUsers WHERE Id = N'{StaffId}';")).ShouldBeEmpty();
        }
        finally
        {
            // The demo user back for the next test, also when an assertion failed (the class's restore resets rows, it does not add them).
            await SeedDatabase.ExecuteAsync(api, $"""
                IF NOT EXISTS (SELECT 1 FROM dbo.IdentityUsers WHERE Id = N'{StaffId}')
                    INSERT INTO dbo.IdentityUsers (Id, UserName, Email, DisplayName, EmailConfirmed, PhoneNumberConfirmed, TwoFactorEnabled, LockoutEnabled, AccessFailedCount)
                    VALUES (N'{StaffId}', N'staff@example.com', N'staff@example.com', N'HelpDesk User', 0, 0, 0, 1, 0);
                """);
        }
    }

    /// <summary>DEV-46: in demo mode a demo account is not deleted (the original deletes it, <c>UserAdministrationController.cs:57-86</c>).</summary>
    [Fact]
    [Trait("Item", "P-020")]
    [Trait("Deviation", "DEV-46")]
    public async Task In_demo_mode_a_demo_account_is_not_deleted()
    {
        using var client = await SignedInClientAsync(_demoHost!, Admin);

        using var response = await client.PostAsync($"/api/admin/users/{StaffId}/delete", null);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).ShouldContain("Unable to change profile details for demo user.");
        (await SeedDatabase.LinesAsync(api, $"SELECT UserName FROM dbo.IdentityUsers WHERE Id = N'{StaffId}';")).ShouldBe(["staff@example.com"]);
    }

    [Fact]
    [Trait("Item", "P-020")]
    public async Task The_administrator_keeps_their_own_administrator_role()
    {
        using var client = await SignedInClientAsync(_host!, Admin);

        using var response = await client.PostAsJsonAsync($"/api/admin/users/{AdminId}", Account(AdminId, Admin, "Admin Person", ["TdInternalUsers"]));

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await RoleNamesAsync(AdminId)).ShouldBe(["TdAdministrators", "TdInternalUsers"]);
        (await SeedDatabase.LinesAsync(api, $"SELECT DisplayName FROM dbo.IdentityUsers WHERE Id = N'{AdminId}';")).ShouldBe(["Admin Person"]);
    }

    [Fact]
    [Trait("Item", "P-020")]
    public async Task Another_users_administrator_role_is_taken_away()
    {
        using var client = await SignedInClientAsync(_host!, Admin);
        await SeedDatabase.ExecuteAsync(api, $"INSERT INTO dbo.IdentityUserRoles (UserId, RoleId) SELECT N'{StaffId}', Id FROM dbo.IdentityRoles WHERE Name = N'TdAdministrators';");

        using var response = await client.PostAsJsonAsync($"/api/admin/users/{StaffId}", Account(StaffId, "staff@example.com", "HelpDesk User", ["TdHelpDeskUsers", "NoSuchRole"]));

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await RoleNamesAsync(StaffId)).ShouldBe(["TdHelpDeskUsers"]);
    }

    [Fact]
    [Trait("Item", "P-020")]
    public async Task A_save_of_a_user_who_does_not_exist_is_not_found()
    {
        using var client = await SignedInClientAsync(_host!, Admin);

        using var response = await client.PostAsJsonAsync("/api/admin/users/no-such-user", Account("no-such-user", "nobody", "Nobody", []));

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    [Trait("Item", "P-020")]
    public async Task A_user_is_deleted_with_their_roles()
    {
        using var client = await SignedInClientAsync(_host!, Admin);
        await SeedDatabase.ExecuteAsync(api, """
            INSERT INTO dbo.IdentityUsers (Id, UserName, Email, DisplayName, EmailConfirmed, PhoneNumberConfirmed, TwoFactorEnabled, LockoutEnabled, AccessFailedCount)
            VALUES (N'gone-soon', N'morgan.diaz', N'morgan.diaz@example.org', N'Morgan Diaz', 0, 0, 0, 1, 0);
            INSERT INTO dbo.IdentityUserRoles (UserId, RoleId) SELECT N'gone-soon', Id FROM dbo.IdentityRoles WHERE Name = N'TdInternalUsers';
            """);

        using var response = await client.PostAsync("/api/admin/users/gone-soon/delete", null);

        (await response.Content.ReadFromJsonAsync<UserDeletedDto>())!.BackToList.ShouldBeTrue();
        (await SeedDatabase.LinesAsync(api, "SELECT Id FROM dbo.IdentityUsers WHERE Id = N'gone-soon' UNION ALL SELECT UserId FROM dbo.IdentityUserRoles WHERE UserId = N'gone-soon';"))
            .ShouldBeEmpty();
    }

    [Fact]
    [Trait("Item", "P-020")]
    public async Task The_administrator_cannot_delete_themselves()
    {
        using var client = await SignedInClientAsync(_host!, Admin);

        using var response = await client.PostAsync($"/api/admin/users/{AdminId}/delete", null);

        (await response.Content.ReadFromJsonAsync<UserDeletedDto>())!.BackToList.ShouldBeFalse();
        (await SeedDatabase.LinesAsync(api, $"SELECT Id FROM dbo.IdentityUsers WHERE Id = N'{AdminId}';")).ShouldBe([AdminId]);
    }

    [Fact]
    [Trait("Item", "P-020")]
    public async Task A_delete_of_a_user_who_does_not_exist_goes_back_to_the_list()
    {
        using var client = await SignedInClientAsync(_host!, Admin);

        using var response = await client.PostAsync("/api/admin/users/no-such-user/delete", null);

        (await response.Content.ReadFromJsonAsync<UserDeletedDto>())!.BackToList.ShouldBeTrue();
    }

    [Fact]
    [Trait("Item", "P-020")]
    public async Task A_new_user_gets_the_default_roles_and_email_notification_settings()
    {
        using var client = await SignedInClientAsync(_demoHost!, Admin);
        await SeedDatabase.ExecuteAsync(api, """UPDATE dbo.ApplicationSettings SET SecuritySettingsJson = N'{"DefaultNewUserRoles":["TdInternalUsers","TdPendingUsers"]}';""");

        using var response = await client.PostAsJsonAsync("/api/admin/new-user", NewUser("morgan.diaz", "morgan.diaz@example.org"));

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await SeedDatabase.LinesAsync(api, """
            SELECT u.UserName + N'|' + u.Email + N'|' + u.DisplayName + N'|' + CAST(u.LockoutEnabled AS nvarchar(1)) + N'|'
                + CAST(s.IsEnabled AS nvarchar(1)) + N'|' + d.DestinationType + N'|' + d.DestinationAddress + N'|' + d.SubscriberName
            FROM dbo.IdentityUsers u
            JOIN notifications.SubscriberPushNotificationSettings s ON s.SubscriberId = u.Id
            JOIN notifications.PushNotificationDestinations d ON d.SubscriberId = u.Id
            WHERE u.UserName = N'morgan.diaz';
            """)).ShouldBe(["morgan.diaz|morgan.diaz@example.org|Morgan Diaz|1|1|email|morgan.diaz@example.org|Morgan Diaz"]);
        (await SeedDatabase.LinesAsync(api, """
            SELECT r.Name FROM dbo.IdentityUserRoles ur JOIN dbo.IdentityRoles r ON r.Id = ur.RoleId JOIN dbo.IdentityUsers u ON u.Id = ur.UserId
            WHERE u.UserName = N'morgan.diaz' ORDER BY r.Name;
            """)).ShouldBe(["TdInternalUsers", "TdPendingUsers"]);
    }

    [Fact]
    [Trait("Item", "P-020")]
    public async Task A_new_user_with_a_taken_name_and_email_is_refused()
    {
        using var client = await SignedInClientAsync(_host!, Admin);

        using var response = await client.PostAsJsonAsync("/api/admin/new-user", NewUser("Staff@Example.com", "staff@example.com"));

        (await RefusalAsync(response)).ShouldBe(["Name Staff@Example.com is already taken.", "Email 'staff@example.com' is already taken."]);
        (await SeedDatabase.LinesAsync(api, "SELECT CAST(COUNT(*) AS nvarchar(10)) FROM dbo.IdentityUsers;")).ShouldBe(["3"]);
    }

    [Fact]
    [Trait("Item", "P-020")]
    public async Task A_new_user_whose_form_breaks_its_rules_is_refused()
    {
        using var client = await SignedInClientAsync(_host!, Admin);

        using var response = await client.PostAsJsonAsync("/api/admin/new-user", NewUser("morgan.diaz", "morgan.diaz@example.org") with { ConfirmPassword = "other-one" });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await SeedDatabase.LinesAsync(api, "SELECT CAST(COUNT(*) AS nvarchar(10)) FROM dbo.IdentityUsers;")).ShouldBe(["3"]);
    }

    [Theory]
    [Trait("Item", "P-020")]
    [InlineData("staff@example.com", "GET", "/api/admin/users?page=1")]
    [InlineData("staff@example.com", "GET", "/api/admin/users/17f78f38-fa68-445f-90de-38896140db28")]
    [InlineData("staff@example.com", "POST", "/api/admin/users/17f78f38-fa68-445f-90de-38896140db28")]
    [InlineData("staff@example.com", "POST", "/api/admin/users/17f78f38-fa68-445f-90de-38896140db28/delete")]
    [InlineData("staff@example.com", "POST", "/api/admin/new-user")]
    [InlineData("user@example.com", "GET", "/api/admin/users?page=1")]
    [InlineData("user@example.com", "GET", "/api/admin/users/17f78f38-fa68-445f-90de-38896140db28")]
    [InlineData("user@example.com", "POST", "/api/admin/users/17f78f38-fa68-445f-90de-38896140db28")]
    [InlineData("user@example.com", "POST", "/api/admin/users/17f78f38-fa68-445f-90de-38896140db28/delete")]
    [InlineData("user@example.com", "POST", "/api/admin/new-user")]
    public async Task A_user_who_is_no_administrator_is_refused(string userName, string method, string address)
    {
        using var client = await SignedInClientAsync(_host!, userName);
        await RefusedAsync(client, method, address);
    }

    /// <summary>A user with only the Pending Approval role is refused too (the original's <c>TdAuthorize(Roles = "TdAdministrators")</c>).</summary>
    [Theory]
    [Trait("Item", "P-020")]
    [InlineData("GET", "/api/admin/users?page=1")]
    [InlineData("GET", "/api/admin/users/17f78f38-fa68-445f-90de-38896140db28")]
    [InlineData("POST", "/api/admin/users/17f78f38-fa68-445f-90de-38896140db28")]
    [InlineData("POST", "/api/admin/users/17f78f38-fa68-445f-90de-38896140db28/delete")]
    [InlineData("POST", "/api/admin/new-user")]
    public async Task A_user_with_only_the_pending_role_is_refused(string method, string address)
    {
        await SeedDatabase.ExecuteAsync(api, $"""
            DELETE FROM dbo.IdentityUserRoles WHERE UserId = N'{UserId}';
            INSERT INTO dbo.IdentityUserRoles (UserId, RoleId) SELECT N'{UserId}', Id FROM dbo.IdentityRoles WHERE Name = N'TdPendingUsers';
            """);
        using var client = await SignedInClientAsync(_host!, "user@example.com");
        await RefusedAsync(client, method, address);
    }

    private async Task RefusedAsync(HttpClient client, string method, string address)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), address);
        request.Content = method == "POST" ? JsonContent.Create(NewUser("morgan.diaz", "morgan.diaz@example.org")) : null;

        using var response = await client.SendAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await SeedDatabase.LinesAsync(api, "SELECT CAST(COUNT(*) AS nvarchar(10)) FROM dbo.IdentityUsers;")).ShouldBe(["3"]);
    }

    private static UserAccountForm Account(string id, string userName, string displayName, string[] roles) => new()
    {
        Id = id,
        UserName = userName,
        Email = userName.Contains('@', StringComparison.Ordinal) ? userName : $"{userName}@example.org",
        DisplayName = displayName,
        Roles = roles,
    };

    private static Register NewUser(string userName, string email) => new()
    {
        UserName = userName,
        Email = email,
        Password = "Secret-12",
        ConfirmPassword = "Secret-12",
        DisplayName = "Morgan Diaz",
    };

    private static async Task<IReadOnlyList<string>> RefusalAsync(HttpResponseMessage response)
    {
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        return problem!.Errors.Count > 0 ? [.. problem.Errors.Values.SelectMany(messages => messages)] : [problem.Title!];
    }

    private async Task<List<string>> RoleNamesAsync(string userId) => await SeedDatabase.LinesAsync(api, $"""
        SELECT r.Name FROM dbo.IdentityUserRoles ur JOIN dbo.IdentityRoles r ON r.Id = ur.RoleId WHERE ur.UserId = N'{userId}' ORDER BY r.Name;
        """);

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
