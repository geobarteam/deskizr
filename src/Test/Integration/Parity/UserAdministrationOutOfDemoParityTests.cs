using System.Text.RegularExpressions;
using Microsoft.Playwright;
using Shouldly;

namespace Deskizr.Test.Integration.Parity;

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

    public async Task DisposeAsync()
    {
        await fixture.ClosePagesAsync();
        await UserAdministrationPages.RestoreAsync(fixture);
    }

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
        await page.Locator(UserAdministrationPages.ChoiceItems(S)).Filter(new() { HasText = "Administrator" }).Locator(S.SettingsChoiceRemove).ClickAsync();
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

        await page.Locator(UserAdministrationPages.ChoiceItems(S)).Filter(new() { HasText = "Administrator" }).Locator(S.SettingsChoiceRemove).ClickAsync();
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
