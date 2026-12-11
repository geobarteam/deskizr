using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.Playwright;
using Shouldly;

namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// Roadmap item P-005: the signed-in user's own account. Original: <c>TicketDesk.Web.Client/Controllers/AccountController.cs</c>
/// (the manage page and its status message, change password refused in demo mode, edit profile), <c>Views/Account/Manage.cshtml</c>,
/// <c>ChangePassword.cshtml</c> and <c>EditProfile.cshtml</c>, <c>Models/AccountViewModel.cs:26-61</c> (the fields' validation). Both
/// applications run in demo mode (the reference run's Reset and the port's start with <c>--demo</c>), so a password change is refused
/// for every user. The edit-profile form posts no user name, which its model requires, so a save is refused with that message and
/// nothing is written. A user other than the demo users is copied from the regular demo user with the same SQL on both.
/// </summary>
[Collection(ParityGroup.Name)]
public sealed class AccountParityTests(ParityFixture fixture) : IAsyncLifetime
{
    private const string DemoPassword = "123456";

    public Task InitializeAsync() => Task.CompletedTask;

    /// <summary>The users a test added leave with it, so the other parity tests see the demo data only.</summary>
    public async Task DisposeAsync() => await ExecuteAsync("DELETE FROM dbo.IdentityUsers WHERE UserName LIKE N'p005-%'");

    [Fact]
    [Trait("Item", "P-005")]
    public async Task The_manage_page_links_to_edit_profile_and_change_password()
    {
        var page = await SignedInPageAsync("user@example.com");

        await page.GotoAsync("account/manage");

        await Assertions.Expect(page).ToHaveTitleAsync("Manage Account");
        await Assertions.Expect(page.Locator(fixture.Selectors.AccountLegend)).ToHaveTextAsync("Manage your account");
        (await page.Locator(fixture.Selectors.AccountLinks).EvaluateAllAsync<string[]>("links => links.map(l => l.textContent.trim() + ' ' + l.getAttribute('href'))"))
            .ShouldBe(["Edit Profile /account/edit-profile", "Change Password /account/change-password"]);
        await Assertions.Expect(page.Locator(fixture.Selectors.AccountStatusMessage)).ToHaveCountAsync(0);
    }

    /// <summary>The status message of the manage page names an outcome by the enum's name, whatever the case, or by its number.</summary>
    [Theory]
    [Trait("Item", "P-005")]
    [InlineData("ChangePasswordSuccess", "Your password has been changed.")]
    [InlineData("profilesavesuccess", "Your profile has been updated.")]
    [InlineData("Error", "An error has occurred.")]
    [InlineData("1", "Your profile has been updated.")]
    public async Task The_manage_page_shows_the_status_message_its_address_names(string message, string expected)
    {
        var page = await SignedInPageAsync("staff@example.com");

        await page.GotoAsync($"account/manage?Message={message}");

        await Assertions.Expect(page.Locator(fixture.Selectors.AccountStatusMessage)).ToHaveTextAsync(expected);
    }

    [Theory]
    [Trait("Item", "P-005")]
    [InlineData("bogus")]
    [InlineData("7")]
    public async Task The_manage_page_shows_no_status_message_for_an_outcome_it_does_not_know(string message)
    {
        var page = await SignedInPageAsync("staff@example.com");

        await page.GotoAsync($"account/manage?Message={message}");

        await Assertions.Expect(page.Locator(fixture.Selectors.AccountLegend)).ToHaveTextAsync("Manage your account");
        await Assertions.Expect(page.Locator(fixture.Selectors.AccountStatusMessage)).ToHaveCountAsync(0);
    }

    [Fact]
    [Trait("Item", "P-005")]
    public async Task The_change_password_page_shows_its_form()
    {
        var page = await SignedInPageAsync("user@example.com");

        await page.GotoAsync("account/change-password");

        await Assertions.Expect(page).ToHaveTitleAsync("Change Password");
        await Assertions.Expect(page.Locator(fixture.Selectors.AccountLegend)).ToHaveTextAsync("Manage your account");
        await Assertions.Expect(page.Locator(fixture.Selectors.AccountHeader)).ToHaveTextAsync("Change Password");
        await Assertions.Expect(page.Locator(fixture.Selectors.AccountLabels)).ToHaveTextAsync([
            new Regex(@"^\s*Current password\s*$"), new Regex(@"^\s*New password\s*$"), new Regex(@"^\s*Confirm new password\s*$")]);
        await Assertions.Expect(page.Locator(fixture.Selectors.AccountOldPassword)).ToHaveAttributeAsync("type", "password");
        await Assertions.Expect(page.Locator(fixture.Selectors.AccountNewPassword)).ToHaveAttributeAsync("type", "password");
        await Assertions.Expect(page.Locator(fixture.Selectors.AccountConfirmPassword)).ToHaveAttributeAsync("type", "password");
        await Assertions.Expect(page.Locator(fixture.Selectors.AccountSubmit)).ToHaveTextAsync("Change Password");
        await Assertions.Expect(page.Locator(fixture.Selectors.AccountBackLink)).ToHaveTextAsync("Back to account options");
        await Assertions.Expect(page.Locator(fixture.Selectors.AccountBackLink)).ToHaveAttributeAsync("href", "/account/manage");
    }

    [Theory]
    [Trait("Item", "P-005")]
    [InlineData("", "", "", new[] { "The Current password field is required.", "The New password field is required." })]
    [InlineData(DemoPassword, "abc", "abd", new[] { "The New password must be at least 6 characters long.", "The new password and confirmation password do not match." })]
    [InlineData(DemoPassword, "abcdefg", "abcdefh", new[] { "The new password and confirmation password do not match." })]
    public async Task Change_password_names_each_field_its_form_refuses(string oldPassword, string newPassword, string confirmPassword, string[] expected)
    {
        var page = await SignedInPageAsync("user@example.com");
        await page.GotoAsync("account/change-password");

        await FillPasswordsAsync(page, oldPassword, newPassword, confirmPassword);

        await Assertions.Expect(page.Locator(fixture.Selectors.ValidationSummary)).ToHaveTextAsync(expected);
        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "account/change-password").ToString());
    }

    /// <summary>
    /// In demo mode a password change is refused for every user, a demo user or not, and whatever the current password: the
    /// password stays as it was, and the form comes back empty (<c>AccountController.cs:59-63</c>).
    /// </summary>
    [Theory]
    [Trait("Item", "P-005")]
    [InlineData("admin@example.com", DemoPassword)]
    [InlineData("user@example.com", "not-the-password")]
    [InlineData("p005-pending@elsewhere.test", DemoPassword)]
    public async Task Change_password_is_refused_in_demo_mode_and_the_password_stays(string userName, string oldPassword)
    {
        await AddUserAsync(userName, "Pending User", "TdPendingUsers");
        var page = await SignedInPageAsync(userName);
        var hashBefore = await PasswordHashAsync(userName);
        await page.GotoAsync("account/change-password");

        await FillPasswordsAsync(page, oldPassword, "abcdefg", "abcdefg");

        await Assertions.Expect(page.Locator(fixture.Selectors.ValidationSummary)).ToHaveTextAsync(["Unable to change profile details for demo user."]);
        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "account/change-password").ToString());
        await Assertions.Expect(page.Locator(fixture.Selectors.AccountOldPassword)).ToHaveValueAsync(string.Empty);
        await Assertions.Expect(page.Locator(fixture.Selectors.AccountNewPassword)).ToHaveValueAsync(string.Empty);
        await Assertions.Expect(page.Locator(fixture.Selectors.AccountConfirmPassword)).ToHaveValueAsync(string.Empty);
        (await PasswordHashAsync(userName)).ShouldBe(hashBefore);
    }

    [Fact]
    [Trait("Item", "P-005")]
    public async Task The_edit_profile_page_shows_the_users_email_and_display_name()
    {
        var page = await SignedInPageAsync("staff@example.com");

        await page.GotoAsync("account/edit-profile");

        await Assertions.Expect(page).ToHaveTitleAsync("Account Profile");
        await Assertions.Expect(page.Locator(fixture.Selectors.AccountLegend)).ToHaveTextAsync("Manage your account");
        await Assertions.Expect(page.Locator(fixture.Selectors.AccountHeader)).ToHaveTextAsync("Account Profile");
        await Assertions.Expect(page.Locator(fixture.Selectors.AccountLabels)).ToHaveTextAsync([new Regex(@"^\s*Email\s*$"), new Regex(@"^\s*Display Name\s*$")]);
        await Assertions.Expect(page.Locator(fixture.Selectors.AccountEmail)).ToHaveValueAsync("staff@example.com");
        await Assertions.Expect(page.Locator(fixture.Selectors.AccountDisplayName)).ToHaveValueAsync("HelpDesk User");
        await Assertions.Expect(page.Locator(fixture.Selectors.AccountSubmit)).ToHaveTextAsync("Save");
        await Assertions.Expect(page.Locator(fixture.Selectors.AccountBackLink)).ToHaveTextAsync("Back to account options");
        await Assertions.Expect(page.Locator(fixture.Selectors.AccountBackLink)).ToHaveAttributeAsync("href", "/account/manage");
    }

    /// <summary>
    /// The form posts no user name, which the original's model requires (<c>AccountViewModel.cs:47-50</c>), so every save is refused
    /// with that message before the demo check: the profile stays as it was, and the form keeps what was typed.
    /// </summary>
    [Theory]
    [Trait("Item", "P-005")]
    [InlineData("user@example.com", "user@example.com", "Regular User")]
    [InlineData("user@example.com", "p005-new@elsewhere.test", "Renamed User")]
    [InlineData("p005-own@elsewhere.test", "p005-other@elsewhere.test", "Renamed User")]
    public async Task Saving_the_profile_is_refused_for_the_missing_user_name_and_nothing_changes(string userName, string email, string displayName)
    {
        await AddUserAsync(userName, "Own User", "TdInternalUsers");
        var page = await SignedInPageAsync(userName);
        var before = await ProfileAsync(userName);
        await page.GotoAsync("account/edit-profile");
        await Assertions.Expect(page.Locator(fixture.Selectors.AccountEmail)).ToHaveValueAsync(userName);

        await FillProfileAsync(page, email, displayName);

        await Assertions.Expect(page.Locator(fixture.Selectors.ValidationSummary)).ToHaveTextAsync(["The Username field is required."]);
        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "account/edit-profile").ToString());
        await Assertions.Expect(page.Locator(fixture.Selectors.AccountEmail)).ToHaveValueAsync(email);
        await Assertions.Expect(page.Locator(fixture.Selectors.AccountDisplayName)).ToHaveValueAsync(displayName);
        (await ProfileAsync(userName)).ShouldBe(before);
    }

    [Theory]
    [Trait("Item", "P-005")]
    [InlineData("", "", new[] { "The Email field is required.", "The Display Name field is required." }, "The Email field is required.")]
    [InlineData("not-an-address", "Regular User", new[] { "The Email field is not a valid e-mail address." }, "The Email field is not a valid e-mail address.")]
    public async Task Edit_profile_names_each_field_its_form_refuses(string email, string displayName, string[] expected, string emailMessage)
    {
        var page = await SignedInPageAsync("user@example.com");
        await page.GotoAsync("account/edit-profile");
        await Assertions.Expect(page.Locator(fixture.Selectors.AccountEmail)).ToHaveValueAsync("user@example.com");

        await FillProfileAsync(page, email, displayName);

        await Assertions.Expect(page.Locator(fixture.Selectors.ValidationSummary)).ToHaveTextAsync(expected);
        await Assertions.Expect(page.Locator(fixture.Selectors.FieldValidationErrors)).ToHaveTextAsync([emailMessage]);
        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "account/edit-profile").ToString());
    }

    /// <summary>
    /// A refused save, then the fields emptied and Save again: the summary names only what the form refuses now, never the earlier
    /// refusal (the parity review of 2026-12-11, D-1).
    /// </summary>
    [Fact]
    [Trait("Item", "P-005")]
    public async Task A_second_save_the_form_refuses_shows_only_the_forms_messages()
    {
        var page = await SignedInPageAsync("user@example.com");
        await page.GotoAsync("account/edit-profile");
        await Assertions.Expect(page.Locator(fixture.Selectors.AccountEmail)).ToHaveValueAsync("user@example.com");
        await FillProfileAsync(page, "user@example.com", "Renamed User");
        await Assertions.Expect(page.Locator(fixture.Selectors.ValidationSummary)).ToHaveTextAsync(["The Username field is required."]);

        await FillProfileAsync(page, string.Empty, string.Empty);

        await Assertions.Expect(page.Locator(fixture.Selectors.ValidationSummary)).ToHaveTextAsync(["The Email field is required.", "The Display Name field is required."]);
        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "account/edit-profile").ToString());
    }

    [Fact]
    [Trait("Item", "P-005")]
    public async Task The_back_link_of_a_form_returns_to_the_manage_page()
    {
        var page = await SignedInPageAsync("user@example.com");
        await page.GotoAsync("account/manage");
        await page.Locator(fixture.Selectors.AccountLinks, new() { HasText = "Change Password" }).ClickAsync();
        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "account/change-password").ToString());

        await page.Locator(fixture.Selectors.AccountBackLink).ClickAsync();

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "account/manage").ToString());
        await page.Locator(fixture.Selectors.AccountLinks, new() { HasText = "Edit Profile" }).ClickAsync();
        await Assertions.Expect(page.Locator(fixture.Selectors.AccountEmail)).ToHaveValueAsync("user@example.com");
    }

    /// <summary>A page signed in as <paramref name="userName"/> (password 123456), waited for until the account menu names the user.</summary>
    private async Task<IPage> SignedInPageAsync(string userName)
    {
        var page = await fixture.NewPageAsync();
        await page.GotoAsync("user/sign-in");
        await page.Locator(fixture.Selectors.SignInUserNameOrEmail).FillAsync(userName);
        await page.Locator(fixture.Selectors.SignInPassword).FillAsync(DemoPassword);
        await page.Locator(fixture.Selectors.SignInSubmit).ClickAsync();
        await Assertions.Expect(page).ToHaveURLAsync(fixture.BaseUrl.ToString());
        await Assertions.Expect(page.Locator(fixture.Selectors.UserMenuToggle)).ToBeVisibleAsync();
        return page;
    }

    private async Task FillPasswordsAsync(IPage page, string oldPassword, string newPassword, string confirmPassword)
    {
        await page.Locator(fixture.Selectors.AccountOldPassword).FillAsync(oldPassword);
        await page.Locator(fixture.Selectors.AccountNewPassword).FillAsync(newPassword);
        await page.Locator(fixture.Selectors.AccountConfirmPassword).FillAsync(confirmPassword);
        await page.Locator(fixture.Selectors.AccountSubmit).ClickAsync();
    }

    private async Task FillProfileAsync(IPage page, string email, string displayName)
    {
        await page.Locator(fixture.Selectors.AccountEmail).FillAsync(email);
        await page.Locator(fixture.Selectors.AccountDisplayName).FillAsync(displayName);
        await page.Locator(fixture.Selectors.AccountSubmit).ClickAsync();
    }

    /// <summary>
    /// A user copied from the regular demo user (its password, 123456, and its security stamp) in another role, its e-mail address its
    /// user name, by the same SQL on both; nothing for a user name that exists already (a demo user).
    /// </summary>
    private Task AddUserAsync(string userName, string displayName, string role) => ExecuteAsync(
        """
        DECLARE @id nvarchar(128) = CONVERT(nvarchar(128), NEWID());
        INSERT INTO dbo.IdentityUsers (Id, DisplayName, Email, EmailConfirmed, PasswordHash, SecurityStamp, PhoneNumber, PhoneNumberConfirmed,
            TwoFactorEnabled, LockoutEndDateUtc, LockoutEnabled, AccessFailedCount, UserName)
        SELECT @id, @displayName, @userName, 0, PasswordHash, SecurityStamp, NULL, 0, 0, NULL, 1, 0, @userName
        FROM dbo.IdentityUsers WHERE UserName = N'user@example.com'
            AND NOT EXISTS (SELECT 1 FROM dbo.IdentityUsers WHERE UserName = @userName);
        INSERT INTO dbo.IdentityUserRoles (UserId, RoleId) SELECT u.Id, r.Id FROM dbo.IdentityUsers u, dbo.IdentityRoles r
            WHERE u.Id = @id AND r.Name = @role;
        """,
        ("@userName", userName), ("@displayName", displayName), ("@role", role));

    private Task<string> PasswordHashAsync(string userName) =>
        ScalarAsync("SELECT PasswordHash FROM dbo.IdentityUsers WHERE UserName = @userName", ("@userName", userName));

    private Task<string> ProfileAsync(string userName) =>
        ScalarAsync("SELECT Email + N'|' + DisplayName + N'|' + ISNULL(SecurityStamp, N'') FROM dbo.IdentityUsers WHERE UserName = @userName", ("@userName", userName));

    private async Task ExecuteAsync(string sql, params (string Name, string Value)[] parameters)
    {
        await using var connection = new SqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        await command.ExecuteNonQueryAsync();
    }

    private async Task<string> ScalarAsync(string sql, params (string Name, string Value)[] parameters)
    {
        await using var connection = new SqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        return (string)(await command.ExecuteScalarAsync())!;
    }
}
