using System.Text.RegularExpressions;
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

    public async Task DisposeAsync()
    {
        await fixture.ClosePagesAsync();
        await UserAdministrationPages.RestoreAsync(fixture);
    }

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
