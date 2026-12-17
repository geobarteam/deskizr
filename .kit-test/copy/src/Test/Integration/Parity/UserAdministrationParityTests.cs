using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.Playwright;
using Shouldly;

namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// Roadmap item P-020: the user administration, in demo mode. Original: <c>TicketDesk.Web.Client/Controllers/UserAdministrationController.cs</c>
/// (<c>/admin/users</c>, <c>/admin/user/{id}</c>, <c>/admin/new</c>, administrators only), <c>Views/UserAdministration/</c> and
/// <c>Scripts/ticketdesk/admin-edit-user.js</c>. The forms post JSON to the API on the port (DEV-7). Each test puts the demo users back,
/// with the same SQL on both.
/// </summary>
[Collection(ParityGroup.Name)]
public sealed class UserAdministrationParityTests(ParityFixture fixture) : IAsyncLifetime
{
    private ParitySelectors S => fixture.Selectors;

    public Task InitializeAsync() => UserAdministrationPages.RestoreAsync(fixture);

    public Task DisposeAsync() => UserAdministrationPages.RestoreAsync(fixture);

    /// <summary>
    /// The administrator menu's "Manage Users" opens the list: each user by display name and user name, ordered by display name, with
    /// their roles' display names and an open lock; one page; the link to a new user.
    /// </summary>
    [Fact]
    [Trait("Item", "P-020")]
    public async Task The_list_shows_each_user_with_roles_and_status()
    {
        var page = await UserAdministrationPages.AdministratorPageAsync(fixture);

        await page.Locator(S.AdminMenuToggle).ClickAsync();
        await page.Locator(S.AdminMenuLinks).GetByText("Manage Users", new() { Exact = true }).ClickAsync();

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "admin/users").ToString());
        await Assertions.Expect(page).ToHaveTitleAsync(new Regex("User Management"));
        await Assertions.Expect(page.Locator("main legend")).ToHaveTextAsync(new Regex(@"^\s*Manage User Accounts\s*$"));
        await Assertions.Expect(page.Locator("main table th")).ToHaveTextAsync([new Regex(@"^\s*User\s*$"), new Regex(@"^\s*Roles\s*$"), new Regex(@"^\s*Status\s*$")]);
        await Assertions.Expect(page.Locator(UserAdministrationPages.RowLinks)).ToHaveTextAsync(
            [UserAdministrationPages.Exactly("Admin User (admin@example.com)"), UserAdministrationPages.Exactly("HelpDesk User (staff@example.com)"), UserAdministrationPages.Exactly("Regular User (user@example.com)")]);
        await Assertions.Expect(page.Locator(UserAdministrationPages.RowLinks).First).ToHaveAttributeAsync("href", "/admin/user/64165817-9cb5-472f-8bfb-6a35ca54be6a");
        await Assertions.Expect(page.Locator(UserAdministrationPages.RowRoles)).ToHaveTextAsync(["Administrator", "Help Desk Staff", "Internal User"]);
        await Assertions.Expect(page.Locator(UserAdministrationPages.RowLocks)).ToHaveCountAsync(3);
        foreach (var icon in await page.Locator(UserAdministrationPages.RowLocks).AllAsync())
        {
            await Assertions.Expect(icon).ToHaveClassAsync(new Regex(@"\bfa-unlock\b"));
        }

        await Assertions.Expect(page.Locator("#userListBody .pagination li")).ToHaveTextAsync(["1"]);
        await Assertions.Expect(page.Locator("main a.btn-primary")).ToHaveAttributeAsync("href", "/admin/new");
    }

    /// <summary>
    /// "New User" creates a user with the default new user roles (Pending Approval), and e-mail notification settings on their address,
    /// and goes back to the list, where the user shows in display name order.
    /// </summary>
    [Fact]
    [Trait("Item", "P-020")]
    public async Task A_new_user_is_created_with_the_default_roles_and_listed()
    {
        var page = await UserAdministrationPages.AdministratorPageAsync(fixture);
        await page.GotoAsync("admin/users");
        await page.Locator("main a.btn-primary").ClickAsync();

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "admin/new").ToString());
        await Assertions.Expect(page).ToHaveTitleAsync(new Regex("New User"));
        await Assertions.Expect(page.Locator("main legend")).ToHaveTextAsync(new Regex(@"^\s*Create User\s*$"));
        await UserAdministrationPages.CreateAsync(page, "morgan.diaz", "morgan.diaz@example.org", "Morgan Diaz");

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "admin/users").ToString());
        await Assertions.Expect(page.Locator(UserAdministrationPages.RowLinks)).ToHaveTextAsync(
        [
            UserAdministrationPages.Exactly("Admin User (admin@example.com)"), UserAdministrationPages.Exactly("HelpDesk User (staff@example.com)"),
            UserAdministrationPages.Exactly("Morgan Diaz (morgan.diaz)"), UserAdministrationPages.Exactly("Regular User (user@example.com)"),
        ]);
        await Assertions.Expect(page.Locator(UserAdministrationPages.RowRoles)).ToHaveTextAsync(["Administrator", "Help Desk Staff", "Pending Approval", "Internal User"]);
        (await UserAdministrationPages.WaitForLinesAsync(fixture, """
            SELECT CAST(s.IsEnabled AS nvarchar(5)) + N'|' + d.DestinationType + N'|' + d.DestinationAddress + N'|' + d.SubscriberName
            FROM notifications.SubscriberPushNotificationSettings s
            JOIN notifications.PushNotificationDestinations d ON d.SubscriberId = s.SubscriberId
            JOIN dbo.IdentityUsers u ON u.Id = s.SubscriberId
            WHERE u.UserName = N'morgan.diaz';
            """)).ShouldBe(["1|email|morgan.diaz@example.org|Morgan Diaz"]);
    }

    /// <summary>A user name and an e-mail address another user has are refused, each with its message, and the form stays.</summary>
    [Fact]
    [Trait("Item", "P-020")]
    public async Task A_new_user_with_a_taken_name_and_email_is_refused()
    {
        var page = await UserAdministrationPages.AdministratorPageAsync(fixture);
        await page.GotoAsync("admin/new");

        await UserAdministrationPages.CreateAsync(page, "staff@example.com", "staff@example.com", "Another Staff");

        await Assertions.Expect(page.Locator(S.ValidationSummary)).ToHaveTextAsync(["Name staff@example.com is already taken.", "Email 'staff@example.com' is already taken."]);
        page.Url.ShouldBe(new Uri(fixture.BaseUrl, "admin/new").ToString());
        (await UserAdministrationPages.LinesAsync(fixture, "SELECT CAST(COUNT(*) AS nvarchar(10)) FROM dbo.IdentityUsers;")).ShouldBe(["3"]);
    }

    /// <summary>A user's row opens their account: user name, e-mail address, display name, unlocked, enabled, their roles.</summary>
    [Fact]
    [Trait("Item", "P-020")]
    public async Task A_row_opens_the_users_account()
    {
        var page = await UserAdministrationPages.AdministratorPageAsync(fixture);
        await page.GotoAsync("admin/users");

        await page.Locator(UserAdministrationPages.RowLinks).GetByText("HelpDesk User (staff@example.com)").ClickAsync();

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "admin/user/72bdddfb-805a-4883-94b9-aa494f5f52dc").ToString());
        await Assertions.Expect(page).ToHaveTitleAsync(new Regex("Edit User Account"));
        await Assertions.Expect(page.Locator("main legend")).ToHaveTextAsync(new Regex(@"^\s*Manage user account\s*$"));
        await Assertions.Expect(page.Locator("#User_UserName")).ToHaveValueAsync("staff@example.com");
        await Assertions.Expect(page.Locator("#User_Email")).ToHaveValueAsync("staff@example.com");
        await Assertions.Expect(page.Locator("#User_DisplayName")).ToHaveValueAsync("HelpDesk User");
        await Assertions.Expect(page.Locator("#IsLocked")).Not.ToBeCheckedAsync();
        await Assertions.Expect(page.Locator("#IsDisabled")).Not.ToBeCheckedAsync();
        await Assertions.Expect(page.Locator(UserAdministrationPages.Choices(S))).ToHaveTextAsync(["Help Desk Staff"]);
        (await page.Locator("#userroles option").AllTextContentsAsync()).Select(text => text.Trim()).Order(StringComparer.Ordinal)
            .ShouldBe(["Administrator", "Help Desk Staff", "Internal User", "Pending Approval"]);
        await Assertions.Expect(page.Locator("main .panel-footer a:not(.btn)")).ToHaveTextAsync("Back to users");
    }

    /// <summary>
    /// In demo mode a demo user's account (an e-mail address ending in @example.com) is not changed, with the message; the form keeps
    /// what was typed (MVC's helpers show the posted values again).
    /// </summary>
    [Fact]
    [Trait("Item", "P-020")]
    public async Task A_demo_user_is_not_changed_in_demo_mode()
    {
        var page = await UserAdministrationPages.AdministratorPageAsync(fixture);
        await page.GotoAsync("admin/user/72bdddfb-805a-4883-94b9-aa494f5f52dc");
        await Assertions.Expect(page.Locator("#User_DisplayName")).ToHaveValueAsync("HelpDesk User");

        await page.Locator("#User_DisplayName").FillAsync("Changed Name");
        await page.Locator(UserAdministrationPages.Save).ClickAsync();

        await Assertions.Expect(page.Locator(S.ValidationSummary)).ToHaveTextAsync(["Unable to change profile details for demo user."]);
        await Assertions.Expect(page.Locator("#User_DisplayName")).ToHaveValueAsync("Changed Name");
        (await UserAdministrationPages.LinesAsync(fixture, "SELECT DisplayName FROM dbo.IdentityUsers WHERE UserName = N'staff@example.com';")).ShouldBe(["HelpDesk User"]);
    }
}

/// <summary>
/// Roadmap item P-020: the user administration out of demo mode, where the demo users can be changed: the account saved with its lock and
/// its roles, Pending Approval dropped when another role is chosen, the signed-in administrator's own Administrator role kept, a user
/// deleted, and the signed-in administrator not.
/// </summary>
[Collection(UploadParityGroup.Name)]
public sealed class UserAdministrationOutOfDemoParityTests(UploadParityFixture fixture) : IAsyncLifetime
{
    private ParitySelectors S => fixture.Selectors;

    public Task InitializeAsync() => UserAdministrationPages.RestoreAsync(fixture);

    public Task DisposeAsync() => UserAdministrationPages.RestoreAsync(fixture);

    /// <summary>
    /// A save changes the user name, e-mail address and display name, locks the account, and replaces Pending Approval by the role chosen
    /// beside it (the page's script drops Pending Approval as soon as another role is chosen); back on the list the row shows them and a
    /// closed lock.
    /// </summary>
    [Fact]
    [Trait("Item", "P-020")]
    public async Task A_save_changes_the_account_locks_it_and_replaces_the_pending_role()
    {
        var page = await UserAdministrationPages.AdministratorPageAsync(fixture);
        await page.GotoAsync("admin/new");
        await UserAdministrationPages.CreateAsync(page, "morgan.diaz", "morgan.diaz@example.org", "Morgan Diaz");
        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "admin/users").ToString());
        await page.Locator(UserAdministrationPages.RowLinks).GetByText("Morgan Diaz (morgan.diaz)").ClickAsync();
        await Assertions.Expect(page.Locator(UserAdministrationPages.Choices(S))).ToHaveTextAsync(["Pending Approval"]);

        await page.Locator("#User_UserName").FillAsync("morgan.d");
        await page.Locator("#User_Email").FillAsync("m.diaz@example.org");
        await page.Locator("#User_DisplayName").FillAsync("Morgan D. Diaz");
        await page.Locator("#IsLocked").CheckAsync();
        await page.Locator(UserAdministrationPages.Input(S)).PressSequentiallyAsync("Help");
        await page.Keyboard.PressAsync("Enter");
        await Assertions.Expect(page.Locator(UserAdministrationPages.Choices(S))).ToHaveTextAsync(["Help Desk Staff"]);
        await page.Locator(UserAdministrationPages.Save).ClickAsync();

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "admin/users").ToString());
        await Assertions.Expect(page.Locator(UserAdministrationPages.RowLinks).Nth(2)).ToHaveTextAsync(UserAdministrationPages.Exactly("Morgan D. Diaz (morgan.d)"));
        await Assertions.Expect(page.Locator("main table tr.clickable").Nth(2).Locator("td li")).ToHaveTextAsync(["Help Desk Staff"]);
        await Assertions.Expect(page.Locator("main table tr.clickable").Nth(2).Locator("td i")).ToHaveClassAsync(new Regex(@"\bfa-lock\b"));
        (await UserAdministrationPages.LinesAsync(fixture, """
            SELECT u.Email + N'|' + CASE WHEN u.LockoutEndDateUtc > GETUTCDATE() AND u.LockoutEndDateUtc < DATEADD(MINUTE, 6, GETUTCDATE()) THEN N'locked' ELSE N'not locked' END
            FROM dbo.IdentityUsers u WHERE u.UserName = N'morgan.d';
            """)).ShouldBe(["m.diaz@example.org|locked"]);
    }

    /// <summary>
    /// Disabled locks the account until the end of time; read back from the database's <c>datetime</c> that end falls short of the
    /// largest date, so the list shows a closed lock and the edit page shows it locked, not disabled, as the original does.
    /// </summary>
    [Fact]
    [Trait("Item", "P-020")]
    public async Task Disabling_an_account_locks_it_without_end()
    {
        var page = await UserAdministrationPages.AdministratorPageAsync(fixture);
        await page.GotoAsync("admin/user/17f78f38-fa68-445f-90de-38896140db28");
        await Assertions.Expect(page.Locator("#User_DisplayName")).ToHaveValueAsync("Regular User");

        await page.Locator("#IsDisabled").CheckAsync();
        await page.Locator(UserAdministrationPages.Save).ClickAsync();

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "admin/users").ToString());
        await Assertions.Expect(page.Locator("main table tr.clickable").Nth(2).Locator("td i")).ToHaveClassAsync(new Regex(@"\bfa-lock\b"));
        (await UserAdministrationPages.LinesAsync(fixture, "SELECT CONVERT(nvarchar(30), LockoutEndDateUtc, 126) FROM dbo.IdentityUsers WHERE UserName = N'user@example.com';"))
            .ShouldBe(["9999-12-31T23:59:59.997"]);
        await page.GotoAsync("admin/user/17f78f38-fa68-445f-90de-38896140db28");
        await Assertions.Expect(page.Locator("#IsLocked")).ToBeCheckedAsync();
        await Assertions.Expect(page.Locator("#IsDisabled")).Not.ToBeCheckedAsync();
    }

    /// <summary>The signed-in administrator who takes their own Administrator role away keeps it; the rest of the save stands.</summary>
    [Fact]
    [Trait("Item", "P-020")]
    public async Task The_administrator_keeps_their_own_administrator_role()
    {
        var page = await UserAdministrationPages.AdministratorPageAsync(fixture);
        await page.GotoAsync("admin/user/64165817-9cb5-472f-8bfb-6a35ca54be6a");
        await Assertions.Expect(page.Locator(UserAdministrationPages.Choices(S))).ToHaveTextAsync(["Administrator"]);

        await page.Locator("#User_DisplayName").FillAsync("Admin Person");
        await page.Locator(UserAdministrationPages.ChoiceItems(S)).Filter(new() { HasText = "Administrator" }).Locator(S.EditTagRemove).ClickAsync();
        await Assertions.Expect(page.Locator(UserAdministrationPages.Choices(S))).ToHaveCountAsync(0);
        await page.Locator(UserAdministrationPages.Save).ClickAsync();

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "admin/users").ToString());
        await Assertions.Expect(page.Locator(UserAdministrationPages.RowLinks).First).ToHaveTextAsync(UserAdministrationPages.Exactly("Admin Person (admin@example.com)"));
        await Assertions.Expect(page.Locator("main table tr.clickable").First.Locator("td li")).ToHaveTextAsync(["Administrator"]);
    }

    /// <summary>Another administrator's Administrator role can be taken away: only one's own is kept.</summary>
    [Fact]
    [Trait("Item", "P-020")]
    public async Task Another_users_administrator_role_is_taken_away()
    {
        await UserAdministrationPages.ExecuteAsync(fixture, """
            INSERT INTO dbo.IdentityUserRoles (UserId, RoleId)
            SELECT N'72bdddfb-805a-4883-94b9-aa494f5f52dc', Id FROM dbo.IdentityRoles WHERE Name = N'TdAdministrators';
            """);
        var page = await UserAdministrationPages.AdministratorPageAsync(fixture);
        await page.GotoAsync("admin/user/72bdddfb-805a-4883-94b9-aa494f5f52dc");
        await Assertions.Expect(page.Locator(UserAdministrationPages.Choices(S))).ToHaveCountAsync(2);

        await page.Locator(UserAdministrationPages.ChoiceItems(S)).Filter(new() { HasText = "Administrator" }).Locator(S.EditTagRemove).ClickAsync();
        await Assertions.Expect(page.Locator(UserAdministrationPages.Choices(S))).ToHaveTextAsync(["Help Desk Staff"]);
        await page.Locator(UserAdministrationPages.Save).ClickAsync();

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "admin/users").ToString());
        await Assertions.Expect(page.Locator("main table tr.clickable").Nth(1).Locator("td li")).ToHaveTextAsync(["Help Desk Staff"]);
    }

    /// <summary>
    /// A user name and an e-mail address another user has are refused at the save, with the messages; the page shows the values sent
    /// (MVC's helpers show the posted values again) and nothing is stored.
    /// </summary>
    [Fact]
    [Trait("Item", "P-020")]
    public async Task A_save_with_a_taken_name_and_email_is_refused()
    {
        var page = await UserAdministrationPages.AdministratorPageAsync(fixture);
        await page.GotoAsync("admin/user/17f78f38-fa68-445f-90de-38896140db28");
        await Assertions.Expect(page.Locator("#User_DisplayName")).ToHaveValueAsync("Regular User");

        await page.Locator("#User_UserName").FillAsync("staff@example.com");
        await page.Locator("#User_Email").FillAsync("staff@example.com");
        await page.Locator(UserAdministrationPages.Save).ClickAsync();

        await Assertions.Expect(page.Locator(S.ValidationSummary)).ToHaveTextAsync(["Name staff@example.com is already taken.", "Email 'staff@example.com' is already taken."]);
        await Assertions.Expect(page.Locator("#User_UserName")).ToHaveValueAsync("staff@example.com");
        await Assertions.Expect(page.Locator("#User_DisplayName")).ToHaveValueAsync("Regular User");
        page.Url.ShouldBe(new Uri(fixture.BaseUrl, "admin/user/17f78f38-fa68-445f-90de-38896140db28").ToString());
        (await UserAdministrationPages.LinesAsync(fixture, "SELECT UserName + N'|' + Email FROM dbo.IdentityUsers WHERE Id = N'17f78f38-fa68-445f-90de-38896140db28';"))
            .ShouldBe(["user@example.com|user@example.com"]);
    }

    /// <summary>The delete, confirmed in its dialog, removes the user and goes back to the list.</summary>
    [Fact]
    [Trait("Item", "P-020")]
    public async Task A_user_is_deleted()
    {
        var page = await UserAdministrationPages.AdministratorPageAsync(fixture);
        await page.GotoAsync("admin/new");
        await UserAdministrationPages.CreateAsync(page, "morgan.diaz", "morgan.diaz@example.org", "Morgan Diaz");
        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "admin/users").ToString());
        await page.Locator(UserAdministrationPages.RowLinks).GetByText("Morgan Diaz (morgan.diaz)").ClickAsync();
        await Assertions.Expect(page.Locator("#User_DisplayName")).ToHaveValueAsync("Morgan Diaz");

        await page.Locator(UserAdministrationPages.DeleteLink).ClickAsync();
        await Assertions.Expect(page.Locator("#delete-confirm .modal-title")).ToHaveTextAsync("Are you sure you want to delete this account?");
        await page.Locator(UserAdministrationPages.DeleteConfirm).ClickAsync();

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "admin/users").ToString());
        await Assertions.Expect(page.Locator(UserAdministrationPages.RowLinks)).ToHaveTextAsync(
        [
            UserAdministrationPages.Exactly("Admin User (admin@example.com)"), UserAdministrationPages.Exactly("HelpDesk User (staff@example.com)"),
            UserAdministrationPages.Exactly("Regular User (user@example.com)"),
        ]);
        (await UserAdministrationPages.LinesAsync(fixture, "SELECT UserName FROM dbo.IdentityUsers WHERE UserName = N'morgan.diaz';")).ShouldBeEmpty();
    }

    /// <summary>The signed-in administrator's own delete is not done: their account page shows again.</summary>
    [Fact]
    [Trait("Item", "P-020")]
    public async Task The_administrator_cannot_delete_themselves()
    {
        var page = await UserAdministrationPages.AdministratorPageAsync(fixture);
        await page.GotoAsync("admin/user/64165817-9cb5-472f-8bfb-6a35ca54be6a");
        await Assertions.Expect(page.Locator("#User_DisplayName")).ToHaveValueAsync("Admin User");

        await page.Locator(UserAdministrationPages.DeleteLink).ClickAsync();
        await page.Locator(UserAdministrationPages.DeleteConfirm).ClickAsync();

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "admin/user/64165817-9cb5-472f-8bfb-6a35ca54be6a").ToString());
        await Assertions.Expect(page.Locator("#User_DisplayName")).ToHaveValueAsync("Admin User");
        (await UserAdministrationPages.LinesAsync(fixture, "SELECT UserName FROM dbo.IdentityUsers WHERE UserName = N'admin@example.com';")).ShouldBe(["admin@example.com"]);
    }
}

/// <summary>What both classes of P-020's parity tests share: the selectors both applications agree on, the sign-in, the restore.</summary>
internal static class UserAdministrationPages
{
    public const string RowLinks = "main table tr.clickable td:first-child a";
    public const string RowRoles = "main table tr.clickable td:nth-child(2) li";
    public const string RowLocks = "main table tr.clickable td:nth-child(3) i";
    public const string Save = "main button.btn-success";
    public const string DeleteLink = "main .panel-footer a.btn-danger";
    public const string DeleteConfirm = "#delete-confirm .modal-footer .btn-primary";

    /// <summary>The demo users as the demo data has them, the other users and their notification settings removed.</summary>
    private const string RestoreSql = """
        DECLARE @keep TABLE (Id nvarchar(128), UserName nvarchar(256), DisplayName nvarchar(100), RoleName nvarchar(256));
        INSERT INTO @keep VALUES
            (N'64165817-9cb5-472f-8bfb-6a35ca54be6a', N'admin@example.com', N'Admin User', N'TdAdministrators'),
            (N'72bdddfb-805a-4883-94b9-aa494f5f52dc', N'staff@example.com', N'HelpDesk User', N'TdHelpDeskUsers'),
            (N'17f78f38-fa68-445f-90de-38896140db28', N'user@example.com', N'Regular User', N'TdInternalUsers');
        IF OBJECT_ID(N'notifications.PushNotificationDestinations', N'U') IS NOT NULL
            EXEC (N'DELETE FROM notifications.PushNotificationDestinations WHERE SubscriberId NOT IN (SELECT Id FROM dbo.IdentityUsers WHERE Id IN (N''64165817-9cb5-472f-8bfb-6a35ca54be6a'', N''72bdddfb-805a-4883-94b9-aa494f5f52dc'', N''17f78f38-fa68-445f-90de-38896140db28''));
                DELETE FROM notifications.SubscriberPushNotificationSettings WHERE SubscriberId NOT IN (SELECT Id FROM dbo.IdentityUsers WHERE Id IN (N''64165817-9cb5-472f-8bfb-6a35ca54be6a'', N''72bdddfb-805a-4883-94b9-aa494f5f52dc'', N''17f78f38-fa68-445f-90de-38896140db28''));');
        DELETE FROM dbo.IdentityUsers WHERE Id NOT IN (SELECT Id FROM @keep);
        UPDATE u SET UserName = k.UserName, Email = k.UserName, DisplayName = k.DisplayName, LockoutEndDateUtc = NULL, AccessFailedCount = 0
            FROM dbo.IdentityUsers u JOIN @keep k ON k.Id = u.Id;
        DELETE FROM dbo.IdentityUserRoles WHERE UserId IN (SELECT Id FROM @keep);
        INSERT INTO dbo.IdentityUserRoles (UserId, RoleId) SELECT k.Id, r.Id FROM @keep k JOIN dbo.IdentityRoles r ON r.Name = k.RoleName;
        """;

    public static string Choices(ParitySelectors selectors) => string.Format(CultureInfo.InvariantCulture, selectors.SettingsChoiceTexts, "userroles");

    public static string ChoiceItems(ParitySelectors selectors) => string.Format(CultureInfo.InvariantCulture, selectors.SettingsChoices, "userroles");

    public static string Input(ParitySelectors selectors) => string.Format(CultureInfo.InvariantCulture, selectors.SettingsInput, "userroles");

    public static Regex Exactly(string text) => new($@"^\s*{Regex.Escape(text)}\s*$");

    public static Task RestoreAsync(ParityFixture fixture) => ExecuteAsync(fixture, RestoreSql);

    public static async Task<IPage> AdministratorPageAsync(ParityFixture fixture)
    {
        var page = await fixture.NewPageAsync();
        await page.GotoAsync("user/sign-in");
        await page.Locator(fixture.Selectors.SignInUserNameOrEmail).FillAsync("admin@example.com");
        await page.Locator(fixture.Selectors.SignInPassword).FillAsync("123456");
        await page.Locator(fixture.Selectors.SignInSubmit).ClickAsync();
        await Assertions.Expect(page).ToHaveURLAsync(fixture.BaseUrl.ToString());
        await Assertions.Expect(page.Locator(fixture.Selectors.UserMenuToggle)).ToBeVisibleAsync();
        return page;
    }

    /// <summary>Fills the new user form and sends it.</summary>
    public static async Task CreateAsync(IPage page, string userName, string email, string displayName)
    {
        await page.Locator("#UserName").FillAsync(userName);
        await page.Locator("#Email").FillAsync(email);
        await page.Locator("#Password").FillAsync("Secret-12");
        await page.Locator("#ConfirmPassword").FillAsync("Secret-12");
        await page.Locator("#DisplayName").FillAsync(displayName);
        await page.Locator(Save).ClickAsync();
    }

    /// <summary>
    /// The lines of the query once it gives any, within 30 seconds: the original writes the notification settings in the background, and
    /// its notification context creates their tables on its first use.
    /// </summary>
    public static async Task<List<string>> WaitForLinesAsync(ParityFixture fixture, string sql)
    {
        var deadline = DateTime.UtcNow.AddSeconds(30);
        var lines = await LinesOrNoneAsync(fixture, sql);
        while (lines.Count == 0 && DateTime.UtcNow < deadline)
        {
            await Task.Delay(200);
            lines = await LinesOrNoneAsync(fixture, sql);
        }

        return lines;
    }

    private static async Task<List<string>> LinesOrNoneAsync(ParityFixture fixture, string sql)
    {
        try
        {
            return await LinesAsync(fixture, sql);
        }
        catch (SqlException)
        {
            return [];
        }
    }

    public static async Task<List<string>> LinesAsync(ParityFixture fixture, string sql)
    {
        await using var connection = new SqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await using var reader = await command.ExecuteReaderAsync();
        var lines = new List<string>();
        while (await reader.ReadAsync())
        {
            lines.Add(reader.GetString(0));
        }

        return lines;
    }

    public static async Task ExecuteAsync(ParityFixture fixture, string sql)
    {
        await using var connection = new SqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }
}
