using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.Playwright;
using Shouldly;

namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// Roadmap item P-004: sign-in, sign-out, the role-based access of <c>TdAuthorize</c> and the signed-in layout. Original:
/// <c>TicketDesk.Web.Client/Controllers/UserController.cs:114-198</c> (sign-in by user name, then by e-mail, lockout, a local return
/// URL, sign-out), <c>Views/User/Signin.cshtml</c> and <c>Lockout.cshtml</c>, <c>Models/UserViewModel.cs:49-62</c> (the required
/// fields), <c>App_Start/Startup.Auth.cs</c> (the application cookie, sign-in at <c>/user/sign-in</c>),
/// <c>TicketDesk.Web.Identity/TicketDeskUserManager.cs:59-71</c> (lockout after 5 failures for 5 minutes),
/// <c>Infrastructure/Filters/TdAuthorizeAttribute.cs</c> and the role lists of the controllers (an anonymous visitor goes to sign-in,
/// a signed-in user without the role to access denied), <c>Views/Shared/_Layout.cshtml:123-136</c>, <c>_UserMenu.cshtml</c> and
/// <c>_AdminMenu.cshtml</c>. The demo users of the reference run's demo data (password 123456, <c>DemoIdentityDataManager.cs</c>);
/// a user in another state (pending, or to lock out) is copied from the regular demo user with the same SQL on both. The project
/// menu of the signed-in bar is roadmap item P-009's.
/// </summary>
[Collection(ParityGroup.Name)]
public sealed class SignInParityTests(ParityFixture fixture) : IAsyncLifetime
{
    private const string DemoPassword = "123456";

    public Task InitializeAsync() => Task.CompletedTask;

    /// <summary>The users a test added leave with it (their roles and sessions go with them), so the other parity tests see the demo data only.</summary>
    public async Task DisposeAsync()
    {
        await fixture.ClosePagesAsync();
        await using var connection = new SqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM dbo.IdentityUsers WHERE UserName LIKE N'p004-%'";
        await command.ExecuteNonQueryAsync();
    }

    [Fact]
    [Trait("Item", "P-004")]
    public async Task The_sign_in_page_shows_its_form_and_the_demo_credentials()
    {
        var page = await fixture.NewPageAsync();

        await page.GotoAsync("user/sign-in");

        await Assertions.Expect(page.Locator(fixture.Selectors.SignInLegend)).ToHaveTextAsync("Sign In");
        await Assertions.Expect(page.Locator(fixture.Selectors.SignInHeader)).ToHaveTextAsync("Enter your Sign In Credentials");
        await Assertions.Expect(page).ToHaveTitleAsync("Sign In");
        await Assertions.Expect(page.Locator(fixture.Selectors.SignInLabels)).ToHaveTextAsync([
            new Regex(@"^\s*Username / Email\s*$"), new Regex(@"^\s*Password\s*$"), new Regex(@"^\s*Remember me\?\s*$")]);
        await Assertions.Expect(page.Locator(fixture.Selectors.SignInDemoAlert)).ToContainTextAsync("Administrator account: admin@example.com (123456)");
        await Assertions.Expect(page.Locator(fixture.Selectors.SignInDemoAlert)).ToContainTextAsync("Helpdesk user account: staff@example.com (123456)");
        await Assertions.Expect(page.Locator(fixture.Selectors.SignInDemoAlert)).ToContainTextAsync("Standard user account: user@example.com (123456)");
        await Assertions.Expect(page.Locator(fixture.Selectors.SignInSubmit)).ToHaveTextAsync("Sign In");
        await Assertions.Expect(page.Locator(fixture.Selectors.SignInPassword)).ToHaveAttributeAsync("type", "password");
        await Assertions.Expect(page.Locator(fixture.Selectors.SignInRememberMe)).Not.ToBeCheckedAsync();
        // RegisterEnabled is false in the reference run's settings: no link to register.
        await Assertions.Expect(page.Locator(fixture.Selectors.SignInRegisterLink)).ToHaveCountAsync(0);
    }

    [Theory]
    [Trait("Item", "P-004")]
    [InlineData("admin@example.com", "Admin User")]
    [InlineData("staff@example.com", "HelpDesk User")]
    [InlineData("user@example.com", "Regular User")]
    public async Task Signing_in_goes_home_and_the_account_menu_shows_the_users_name_and_their_own_links(string userName, string displayName)
    {
        var page = await fixture.NewPageAsync();

        await SignInAsync(page, userName, DemoPassword);

        await Assertions.Expect(page).ToHaveURLAsync(fixture.BaseUrl.ToString());
        await Assertions.Expect(page.Locator(fixture.Selectors.UserMenuToggle)).ToHaveTextAsync(new Regex($@"^\s*{Regex.Escape(displayName)}\s*$"));
        await page.Locator(fixture.Selectors.UserMenuToggle).ClickAsync();
        await Assertions.Expect(page.Locator(fixture.Selectors.UserMenuLinks)).ToHaveTextAsync([new Regex(@"^\s*My Account\s*$"), new Regex(@"^\s*Log Off\s*$")]);
        await Assertions.Expect(page.Locator(fixture.Selectors.SignedInBar)).ToBeVisibleAsync();
    }

    [Fact]
    [Trait("Item", "P-004")]
    public async Task My_account_in_the_account_menu_opens_the_account_page()
    {
        var page = await fixture.NewPageAsync();
        await SignInAsync(page, "user@example.com", DemoPassword);

        await page.Locator(fixture.Selectors.UserMenuToggle).ClickAsync();
        await page.Locator(fixture.Selectors.UserMenuLinks, new() { HasText = "My Account" }).ClickAsync();

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "account/manage").ToString());
    }

    [Fact]
    [Trait("Item", "P-004")]
    public async Task An_administrator_has_the_settings_menu_in_the_bar_under_the_menu()
    {
        var page = await fixture.NewPageAsync();
        await SignInAsync(page, "admin@example.com", DemoPassword);

        await page.Locator(fixture.Selectors.AdminMenuToggle).ClickAsync();

        (await page.Locator(fixture.Selectors.AdminMenuLinks).EvaluateAllAsync<string[]>("links => links.map(l => l.textContent.trim() + ' ' + l.getAttribute('href'))"))
            .ShouldBe([
                "Manage Users /admin/users",
                "Manage Projects /admin/projects",
                "Application Settings /admin/application-settings",
                "Push Notification Settings /admin/push-notification-settings",
                "Demo Data Management /admin/data-management/demo",
                "Search Management /admin/search-manager",
            ]);
    }

    [Theory]
    [Trait("Item", "P-004")]
    [InlineData("staff@example.com", "HelpDesk User")]
    [InlineData("user@example.com", "Regular User")]
    public async Task A_user_who_is_no_administrator_has_no_settings_menu_in_the_bar(string userName, string displayName)
    {
        var page = await fixture.NewPageAsync();
        await SignInAsync(page, userName, DemoPassword);

        await Assertions.Expect(page.Locator(fixture.Selectors.UserMenuToggle)).ToContainTextAsync(displayName);
        await Assertions.Expect(page.Locator(fixture.Selectors.SignedInBar)).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator(fixture.Selectors.AdminMenuToggle)).ToHaveCountAsync(0);
    }

    [Fact]
    [Trait("Item", "P-004")]
    public async Task Signing_in_without_a_user_name_or_a_password_names_each_required_field()
    {
        var page = await fixture.NewPageAsync();
        await page.GotoAsync("user/sign-in");

        await page.Locator(fixture.Selectors.SignInSubmit).ClickAsync();

        await Assertions.Expect(page.Locator(fixture.Selectors.FieldValidationErrors)).ToHaveTextAsync([
            "The Username / Email field is required.", "The Password field is required."]);
        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "user/sign-in").ToString());
    }

    [Theory]
    [Trait("Item", "P-004")]
    [InlineData("admin@example.com", "wrong-password")]
    [InlineData("nobody@example.com", DemoPassword)]
    [InlineData("nobody", DemoPassword)]
    public async Task A_wrong_password_or_an_unknown_user_is_an_invalid_login_attempt(string userName, string password)
    {
        var page = await fixture.NewPageAsync();

        await SignInAsync(page, userName, password);

        await Assertions.Expect(page.Locator(fixture.Selectors.ValidationSummary)).ToHaveTextAsync("Invalid login attempt.");
        await Assertions.Expect(page.Locator(fixture.Selectors.SignInUserNameOrEmail)).ToHaveValueAsync(userName);
        await Assertions.Expect(page.Locator(fixture.Selectors.AccountMenuToggle)).ToBeVisibleAsync();
    }

    /// <summary>
    /// A user name that holds an @ is tried a second time as an e-mail address (<c>UserController.cs:137-145</c>), and each try counts a
    /// failure: such a user is locked out at the third wrong password, another at the fifth. The right password is refused while locked out.
    /// </summary>
    [Theory]
    [Trait("Item", "P-004")]
    [InlineData("p004-lock@example.com", "p004-lock@example.com", 2)]
    [InlineData("p004-lock", "p004-lock-name@example.com", 4)]
    public async Task Repeated_wrong_passwords_lock_the_account_out(string userName, string email, int invalidAttempts)
    {
        await AddUserAsync(userName, email, "Locked User", "TdInternalUsers");
        var page = await fixture.NewPageAsync();
        await SignInAsync(page, userName, "wrong-password");
        await Assertions.Expect(page.Locator(fixture.Selectors.ValidationSummary)).ToHaveTextAsync("Invalid login attempt.");
        await RepeatWrongPasswordAsync(page, userName, invalidAttempts - 1);

        await SignInAsync(page, userName, "wrong-password");

        await Assertions.Expect(page.Locator(fixture.Selectors.LockoutMessage)).ToHaveTextAsync("Your account has been locked out. Please wait a few minutes and try again.");
        await Assertions.Expect(page.Locator(fixture.Selectors.LockoutLegend)).ToHaveTextAsync("Sign In");
        await Assertions.Expect(page).ToHaveTitleAsync("Locked Out");
        (await ScalarAsync<int>($"SELECT COUNT(*) FROM dbo.IdentityUsers WHERE UserName = N'{userName}' AND AccessFailedCount = 0 AND LockoutEndDateUtc > GETUTCDATE()")).ShouldBe(1);

        await SignInAsync(page, userName, DemoPassword);

        await Assertions.Expect(page.Locator(fixture.Selectors.LockoutMessage)).ToHaveTextAsync("Your account has been locked out. Please wait a few minutes and try again.");
    }

    [Theory]
    [Trait("Item", "P-004")]
    [InlineData("%2Fabout", "about")]
    [InlineData("%2Fabout%3Ffrom%3Dsign-in", "about?from=sign-in")]
    [InlineData("https%3A%2F%2Fexample.com%2F", "")]
    [InlineData("%2F%2Fexample.com%2F", "")]
    public async Task Signing_in_goes_to_a_local_return_url_and_home_for_any_other(string returnUrl, string expected)
    {
        var page = await fixture.NewPageAsync();
        await page.GotoAsync($"user/sign-in?ReturnUrl={returnUrl}");

        await FillAndSubmitAsync(page, "staff@example.com", DemoPassword);

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, expected).ToString());
        await Assertions.Expect(page.Locator(fixture.Selectors.UserMenuToggle)).ToContainTextAsync("HelpDesk User");
    }

    /// <summary>
    /// The return address is checked strictly: whatever its spelling, a sign-in ends on a page of this application, on both. Which page
    /// is not compared: the original shows its error page for such an address, the port its home page.
    /// </summary>
    [Theory]
    [Trait("Item", "P-004")]
    [InlineData("%2F%5Cexample.invalid%2Fa")]
    [InlineData("%2F%09%2Fexample.invalid%2Fa")]
    [InlineData("%2F%0D%2Fexample.invalid%2Fa")]
    [InlineData("%2F%09%5Cexample.invalid%2Fa")]
    [InlineData("~%2F%2Fexample.invalid%2Fa")]
    [InlineData("~%2F%5Cexample.invalid%2Fa")]
    [InlineData("~%2F%09%2Fexample.invalid%2Fa")]
    [InlineData("%2F%2509%2Fexample.invalid%2Fa")]
    [InlineData("%2F%255Cexample.invalid%2Fa")]
    [InlineData("%2F.%2F%2Fexample.invalid%2Fa")]
    public async Task Signing_in_ends_on_a_page_of_this_application_whatever_the_return_address(string returnUrl)
    {
        var page = await fixture.NewPageAsync();
        await page.Context.RouteAsync(new Regex(@"^https?://example\.invalid/"), route => route.FulfillAsync(new() { Body = "another site" }));
        await page.GotoAsync($"user/sign-in?ReturnUrl={returnUrl}");

        await FillAndSubmitAsync(page, "staff@example.com", DemoPassword);

        await Assertions.Expect(page).Not.ToHaveURLAsync(new Regex("/user/sign-in"));
        new Uri(page.Url).Authority.ShouldBe(fixture.BaseUrl.Authority);
    }

    [Theory]
    [Trait("Item", "P-004")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Remember_me_keeps_the_session_cookie_for_fourteen_days_and_otherwise_for_the_browser_session(bool rememberMe)
    {
        var page = await fixture.NewPageAsync();

        await SignInAsync(page, "user@example.com", DemoPassword, rememberMe);
        await Assertions.Expect(page.Locator(fixture.Selectors.UserMenuToggle)).ToContainTextAsync("Regular User");

        var cookie = (await page.Context.CookiesAsync([fixture.BaseUrl.ToString()])).Single(c => c.Name == fixture.Selectors.SessionCookie);
        cookie.HttpOnly.ShouldBeTrue();
        (cookie.Expires > 0).ShouldBe(rememberMe);
        DateTimeOffset.FromUnixTimeSeconds((long)Math.Max(cookie.Expires, 0)).ShouldBe(
            rememberMe ? DateTimeOffset.UtcNow.AddDays(14) : DateTimeOffset.UnixEpoch, TimeSpan.FromMinutes(10));
    }

    [Fact]
    [Trait("Item", "P-004")]
    public async Task Log_off_signs_out_and_goes_home()
    {
        var page = await fixture.NewPageAsync();
        await SignInAsync(page, "admin@example.com", DemoPassword);
        await Assertions.Expect(page.Locator(fixture.Selectors.UserMenuToggle)).ToContainTextAsync("Admin User");
        await page.GotoAsync("about");
        await Assertions.Expect(page.Locator(fixture.Selectors.UserMenuToggle)).ToContainTextAsync("Admin User");

        await page.Locator(fixture.Selectors.UserMenuToggle).ClickAsync();
        await page.Locator(fixture.Selectors.UserMenuLinks, new() { HasText = "Log Off" }).ClickAsync();

        await Assertions.Expect(page).ToHaveURLAsync(fixture.BaseUrl.ToString());
        await Assertions.Expect(page.Locator(fixture.Selectors.AccountMenuToggle)).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator(fixture.Selectors.SignedInBar)).ToHaveCountAsync(0);
        await page.GotoAsync("admin/users");
        await Assertions.Expect(page).ToHaveURLAsync(SignInWithReturnUrl("admin/users"));
    }

    /// <summary>Every page a role list of <c>TdAuthorize</c> protects, opened anonymously, goes to sign-in with the page as its return URL.</summary>
    [Theory]
    [Trait("Item", "P-004")]
    [InlineData("tickets")]
    [InlineData("ticket/new")]
    [InlineData("search")]
    [InlineData("account/manage")]
    [InlineData("account/change-password")]
    [InlineData("admin/users")]
    [InlineData("admin/projects")]
    [InlineData("admin/application-settings")]
    [InlineData("admin/push-notification-settings")]
    [InlineData("admin/data-management/demo")]
    [InlineData("admin/search-manager")]
    public async Task A_protected_page_opened_anonymously_goes_to_sign_in_with_its_return_url(string route)
    {
        var page = await fixture.NewPageAsync();

        // the redirect may come while the page still loads, which a wait for the load event takes as an interrupted navigation:
        // the navigation is waited for only until it commits, and the address the redirect leads to by the expectation below
        await page.GotoAsync(route, new PageGotoOptions { WaitUntil = WaitUntilState.Commit });

        await Assertions.Expect(page).ToHaveURLAsync(SignInWithReturnUrl(route));
        await Assertions.Expect(page.Locator(fixture.Selectors.SignInLegend)).ToHaveTextAsync("Sign In");
    }

    [Fact]
    [Trait("Item", "P-004")]
    public async Task Signing_in_from_the_redirect_goes_back_to_the_protected_page()
    {
        var page = await fixture.NewPageAsync();
        await page.GotoAsync("admin/users");
        await Assertions.Expect(page).ToHaveURLAsync(SignInWithReturnUrl("admin/users"));

        await FillAndSubmitAsync(page, "admin@example.com", DemoPassword);

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "admin/users").ToString());
    }

    /// <summary>
    /// Every role against every role list of <c>TdAuthorize</c>: the ticket pages (internal users, help desk, administrators), the
    /// account (any signed-in user) and the administration (administrators). A signed-in user without the role goes to access denied.
    /// </summary>
    [Theory]
    [Trait("Item", "P-004")]
    [InlineData("TdAdministrators", "tickets", true)]
    [InlineData("TdAdministrators", "account/manage", true)]
    [InlineData("TdAdministrators", "admin/users", true)]
    [InlineData("TdHelpDeskUsers", "tickets", true)]
    [InlineData("TdHelpDeskUsers", "account/manage", true)]
    [InlineData("TdHelpDeskUsers", "admin/users", false)]
    [InlineData("TdInternalUsers", "tickets", true)]
    [InlineData("TdInternalUsers", "account/manage", true)]
    [InlineData("TdInternalUsers", "admin/users", false)]
    [InlineData("TdPendingUsers", "tickets", false)]
    [InlineData("TdPendingUsers", "account/manage", true)]
    [InlineData("TdPendingUsers", "admin/users", false)]
    public async Task Each_role_opens_the_pages_its_role_lists_allow_and_goes_to_access_denied_for_the_others(string role, string route, bool allowed)
    {
        var userName = $"p004-{role.ToUpperInvariant()}-{route.Replace('/', '-').ToUpperInvariant()}@example.com".ToLowerInvariant();
        await AddUserAsync(userName, userName, "Role User", role);
        var page = await fixture.NewPageAsync();
        await SignInAsync(page, userName, DemoPassword);
        await Assertions.Expect(page.Locator(fixture.Selectors.UserMenuToggle)).ToContainTextAsync("Role User");

        await page.GotoAsync(route);
        await Assertions.Expect(page.Locator(fixture.Selectors.UserMenuToggle)).ToContainTextAsync("Role User");

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, allowed ? route : "access-denied").ToString());
        await Assertions.Expect(page.Locator(fixture.Selectors.SignInPassword)).ToHaveCountAsync(0);
    }

    private string SignInWithReturnUrl(string route) =>
        new Uri(fixture.BaseUrl, $"user/sign-in?ReturnUrl={Uri.EscapeDataString("/" + route)}").ToString();

    private async Task SignInAsync(IPage page, string userNameOrEmail, string password, bool rememberMe = false)
    {
        await page.GotoAsync("user/sign-in");
        await FillAndSubmitAsync(page, userNameOrEmail, password, rememberMe);
    }

    private async Task FillAndSubmitAsync(IPage page, string userNameOrEmail, string password, bool rememberMe = false)
    {
        await page.Locator(fixture.Selectors.SignInUserNameOrEmail).FillAsync(userNameOrEmail);
        await page.Locator(fixture.Selectors.SignInPassword).FillAsync(password);
        await page.Locator(fixture.Selectors.SignInRememberMe).SetCheckedAsync(rememberMe);
        await page.Locator(fixture.Selectors.SignInSubmit).ClickAsync();
    }

    private async Task RepeatWrongPasswordAsync(IPage page, string userName, int times)
    {
        foreach (var _ in Enumerable.Range(0, times))
        {
            await SignInAsync(page, userName, "wrong-password");
            await Assertions.Expect(page.Locator(fixture.Selectors.ValidationSummary)).ToHaveTextAsync("Invalid login attempt.");
        }
    }

    /// <summary>A user copied from the regular demo user (its password, 123456, and its security stamp) in another role, by the same SQL on both.</summary>
    private async Task AddUserAsync(string userName, string email, string displayName, string role)
    {
        await using var connection = new SqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            DECLARE @id nvarchar(128) = CONVERT(nvarchar(128), NEWID());
            INSERT INTO dbo.IdentityUsers (Id, DisplayName, Email, EmailConfirmed, PasswordHash, SecurityStamp, PhoneNumber, PhoneNumberConfirmed,
                TwoFactorEnabled, LockoutEndDateUtc, LockoutEnabled, AccessFailedCount, UserName)
            SELECT @id, @displayName, @email, 0, PasswordHash, SecurityStamp, NULL, 0, 0, NULL, 1, 0, @userName
            FROM dbo.IdentityUsers WHERE UserName = N'user@example.com';
            INSERT INTO dbo.IdentityUserRoles (UserId, RoleId) SELECT @id, Id FROM dbo.IdentityRoles WHERE Name = @role;
            """;
        command.Parameters.AddWithValue("@userName", userName);
        command.Parameters.AddWithValue("@email", email);
        command.Parameters.AddWithValue("@displayName", displayName);
        command.Parameters.AddWithValue("@role", role);
        await command.ExecuteNonQueryAsync();
    }

    private async Task<T> ScalarAsync<T>(string sql)
    {
        await using var connection = new SqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        return (T)(await command.ExecuteScalarAsync())!;
    }
}
