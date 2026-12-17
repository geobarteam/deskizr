using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.Playwright;
using Shouldly;

namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// Roadmap item P-006, with self-registration on (both applications started with <c>--register</c>). Original:
/// <c>TicketDesk.Web.Client/Controllers/UserController.cs:54-112</c>, <c>Views/User/Register.cshtml</c>, <c>Models/UserViewModel.cs:20-47</c>
/// (the form's rules, checked in the browser), <c>TicketDesk.Web.Identity/TicketDeskUserManager.cs:52-56</c> (a user name and an e-mail
/// address used once), <c>Views/User/Signin.cshtml:61-65</c> and <c>Views/Shared/_UserMenu.cshtml:38-41</c> (the links to the page). A
/// registered user gets the default new user roles (always TdPendingUsers), is signed in for the browser session and gets e-mail
/// notification settings. The users a test registers leave with it.
/// </summary>
[Collection(RegistrationParityGroup.Name)]
public sealed class RegisterParityTests(RegistrationParityFixture fixture) : IAsyncLifetime
{
    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => ExecuteAsync(
        """
        IF OBJECT_ID(N'notifications.PushNotificationDestinations', N'U') IS NOT NULL
        BEGIN
            DELETE d FROM notifications.PushNotificationDestinations d JOIN dbo.IdentityUsers u ON u.Id = d.SubscriberId WHERE u.UserName LIKE N'p006-%';
            DELETE s FROM notifications.SubscriberPushNotificationSettings s JOIN dbo.IdentityUsers u ON u.Id = s.SubscriberId WHERE u.UserName LIKE N'p006-%';
        END;
        IF OBJECT_ID(N'deskizr.UserSessions', N'U') IS NOT NULL
            DELETE s FROM deskizr.UserSessions s JOIN dbo.IdentityUsers u ON u.Id = s.UserId WHERE u.UserName LIKE N'p006-%';
        DELETE ur FROM dbo.IdentityUserRoles ur JOIN dbo.IdentityUsers u ON u.Id = ur.UserId WHERE u.UserName LIKE N'p006-%';
        DELETE FROM dbo.IdentityUsers WHERE UserName LIKE N'p006-%';
        """);

    [Fact]
    [Trait("Item", "P-006")]
    public async Task The_register_page_shows_its_form()
    {
        var page = await fixture.NewPageAsync();

        await page.GotoAsync("user/register");

        await Assertions.Expect(page).ToHaveTitleAsync("Register");
        await Assertions.Expect(page.Locator(fixture.Selectors.AccountLegend)).ToHaveTextAsync("Register for a new user account");
        await Assertions.Expect(page.Locator(fixture.Selectors.AccountHeader)).ToHaveTextAsync("Account Details");
        await Assertions.Expect(page.Locator(fixture.Selectors.AccountLabels)).ToHaveTextAsync([
            new Regex(@"^\s*Username\s*$"), new Regex(@"^\s*Email\s*$"), new Regex(@"^\s*Password\s*$"),
            new Regex(@"^\s*Confirm password\s*$"), new Regex(@"^\s*Display Name\s*$")]);
        await Assertions.Expect(page.Locator(fixture.Selectors.RegisterPassword)).ToHaveAttributeAsync("type", "password");
        await Assertions.Expect(page.Locator(fixture.Selectors.AccountConfirmPassword)).ToHaveAttributeAsync("type", "password");
        await Assertions.Expect(page.Locator(fixture.Selectors.AccountSubmit)).ToHaveTextAsync("Register");
        await Assertions.Expect(page.Locator(fixture.Selectors.AccountBackLink)).ToHaveTextAsync("Login with an existing account");
        await Assertions.Expect(page.Locator(fixture.Selectors.AccountBackLink)).ToHaveAttributeAsync("href", "/user/sign-in");
    }

    /// <summary>With registration on, the sign-in page and the account menu of an anonymous visitor link to the register page.</summary>
    [Fact]
    [Trait("Item", "P-006")]
    public async Task The_sign_in_page_and_the_account_menu_link_to_the_register_page()
    {
        var page = await fixture.NewPageAsync();
        await page.GotoAsync("user/sign-in");
        await Assertions.Expect(page.Locator(fixture.Selectors.SignInRegisterLink)).ToHaveTextAsync("Register as a new user");
        await Assertions.Expect(page.Locator(fixture.Selectors.SignInRegisterLink)).ToHaveAttributeAsync("href", "/user/register");

        await page.Locator(fixture.Selectors.AccountMenuToggle).ClickAsync();
        await page.Locator(fixture.Selectors.RegisterLink).ClickAsync();

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "user/register").ToString());
        await Assertions.Expect(page.Locator(fixture.Selectors.AccountHeader)).ToHaveTextAsync("Account Details");
    }

    [Theory]
    [Trait("Item", "P-006")]
    [InlineData("", "", "", "", "", new[] { "The Username field is required.", "The Email field is required.", "The Password field is required.", "The Display Name field is required." })]
    [InlineData("p006-rules", "not-an-address", "abc", "abd", "Rules User", new[] { "The Email field is not a valid e-mail address.", "The Password must be at least 6 characters long.", "The password and confirmation password do not match." })]
    public async Task Register_names_each_field_its_form_refuses(string userName, string email, string password, string confirmPassword, string displayName, string[] expected)
    {
        var page = await fixture.NewPageAsync();
        await page.GotoAsync("user/register");

        await FillAsync(page, userName, email, password, confirmPassword, displayName);

        await Assertions.Expect(page.Locator(fixture.Selectors.ValidationSummary)).ToHaveTextAsync(expected);
        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "user/register").ToString());
        (await CountAsync("SELECT COUNT(*) FROM dbo.IdentityUsers WHERE UserName LIKE N'p006-%'")).ShouldBe(0);
    }

    /// <summary>
    /// A user name and an e-mail address another user has are both refused (ASP.NET Identity 2's user validator, <c>TicketDeskUserManager.cs:52-56</c>):
    /// the form comes back with both messages, the password fields empty and the other fields kept; nobody is added.
    /// </summary>
    [Fact]
    [Trait("Item", "P-006")]
    public async Task A_taken_user_name_and_email_address_are_refused_and_the_passwords_emptied()
    {
        var page = await fixture.NewPageAsync();
        await page.GotoAsync("user/register");
        var users = await CountAsync("SELECT COUNT(*) FROM dbo.IdentityUsers");

        await FillAsync(page, "staff@example.com", "user@example.com", "abcdef", "abcdef", "Someone");

        await Assertions.Expect(page.Locator(fixture.Selectors.ValidationSummary)).ToHaveTextAsync([
            "Name staff@example.com is already taken.", "Email 'user@example.com' is already taken."]);
        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "user/register").ToString());
        await Assertions.Expect(page.Locator(fixture.Selectors.RegisterUserName)).ToHaveValueAsync("staff@example.com");
        await Assertions.Expect(page.Locator(fixture.Selectors.AccountEmail)).ToHaveValueAsync("user@example.com");
        await Assertions.Expect(page.Locator(fixture.Selectors.AccountDisplayName)).ToHaveValueAsync("Someone");
        await Assertions.Expect(page.Locator(fixture.Selectors.RegisterPassword)).ToHaveValueAsync(string.Empty);
        await Assertions.Expect(page.Locator(fixture.Selectors.AccountConfirmPassword)).ToHaveValueAsync(string.Empty);
        (await CountAsync("SELECT COUNT(*) FROM dbo.IdentityUsers")).ShouldBe(users);
    }

    /// <summary>
    /// A registration adds the user in the default new user roles (TdPendingUsers), with nothing confirmed and lockout on, signs them in
    /// and goes home, where the account menu names them; the user gets e-mail notification settings on their address and name (the
    /// original adds those in a background work item, so they are waited for).
    /// </summary>
    [Fact]
    [Trait("Item", "P-006")]
    public async Task Registering_adds_a_pending_user_signs_them_in_and_gives_them_email_notifications()
    {
        var page = await fixture.NewPageAsync();
        await page.GotoAsync("user/register");

        await FillAsync(page, "p006-new", "p006-new@elsewhere.test", "abcdef", "abcdef", "New Person");

        await Assertions.Expect(page).ToHaveURLAsync(fixture.BaseUrl.ToString());
        await Assertions.Expect(page.Locator(fixture.Selectors.UserMenuToggle)).ToHaveTextAsync(new Regex(@"^\s*New Person\s*$"));
        (await ScalarAsync(
            """
            SELECT u.Email + N'|' + u.DisplayName + N'|' + CAST(u.EmailConfirmed AS nvarchar(1)) + N'|' + CAST(u.LockoutEnabled AS nvarchar(1)) + N'|'
                + CAST(u.AccessFailedCount AS nvarchar(10)) + N'|' + ISNULL(CONVERT(nvarchar(30), u.LockoutEndDateUtc), N'') + N'|'
                + (SELECT STRING_AGG(r.Name, N',') FROM dbo.IdentityUserRoles ur JOIN dbo.IdentityRoles r ON r.Id = ur.RoleId WHERE ur.UserId = u.Id)
            FROM dbo.IdentityUsers u WHERE u.UserName = N'p006-new'
            """)).ShouldBe("p006-new@elsewhere.test|New Person|0|1|0||TdPendingUsers");
        (await EventuallyAsync(
            """
            SELECT CAST(s.IsEnabled AS nvarchar(1)) + N'|' + d.DestinationType + N'|' + d.DestinationAddress + N'|' + d.SubscriberName
            FROM notifications.SubscriberPushNotificationSettings s
            JOIN dbo.IdentityUsers u ON u.Id = s.SubscriberId
            JOIN notifications.PushNotificationDestinations d ON d.SubscriberId = s.SubscriberId
            WHERE u.UserName = N'p006-new'
            """)).ShouldBe("1|email|p006-new@elsewhere.test|New Person");
    }

    private async Task FillAsync(IPage page, string userName, string email, string password, string confirmPassword, string displayName)
    {
        await page.Locator(fixture.Selectors.RegisterUserName).FillAsync(userName);
        await page.Locator(fixture.Selectors.AccountEmail).FillAsync(email);
        await page.Locator(fixture.Selectors.RegisterPassword).FillAsync(password);
        await page.Locator(fixture.Selectors.AccountConfirmPassword).FillAsync(confirmPassword);
        await page.Locator(fixture.Selectors.AccountDisplayName).FillAsync(displayName);
        await page.Locator(fixture.Selectors.AccountSubmit).ClickAsync();
    }

    /// <summary>
    /// The value of the query on the notification tables once it has one, asked every half second for up to 30 seconds; null when it
    /// never has. The original's demo database has no notification tables until its notification code first runs.
    /// </summary>
    private async Task<string?> EventuallyAsync(string sql)
    {
        var guarded = $"IF OBJECT_ID(N'notifications.SubscriberPushNotificationSettings', N'U') IS NOT NULL {sql}";
        var deadline = DateTime.UtcNow.AddSeconds(30);
        var value = await ScalarAsync(guarded);
        while (value is null && DateTime.UtcNow < deadline)
        {
            await Task.Delay(500);
            value = await ScalarAsync(guarded);
        }

        return value;
    }

    private async Task<string?> ScalarAsync(string sql)
    {
        await using var connection = new SqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        return await command.ExecuteScalarAsync() as string;
    }

    private async Task<int> CountAsync(string sql)
    {
        await using var connection = new SqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        return (int)(await command.ExecuteScalarAsync())!;
    }

    private async Task ExecuteAsync(string sql)
    {
        await using var connection = new SqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }
}

/// <summary>
/// Roadmap item P-006 with self-registration off, as both applications are configured: the register page goes home
/// (<c>UserController.cs:58-65</c>).
/// </summary>
[Collection(ParityGroup.Name)]
public sealed class RegisterOffParityTests(ParityFixture fixture)
{
    [Fact]
    [Trait("Item", "P-006")]
    public async Task With_registration_off_the_register_page_goes_home()
    {
        var page = await fixture.NewPageAsync();

        await page.GotoAsync("user/register");

        await Assertions.Expect(page).ToHaveURLAsync(fixture.BaseUrl.ToString());
        await Assertions.Expect(page.Locator(fixture.Selectors.RegisterUserName)).ToHaveCountAsync(0);
    }
}
