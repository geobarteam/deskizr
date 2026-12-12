using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Deskizr.Contracts.Users;
using Deskizr.Host.TicketDesk.Api.Identity;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Shouldly;

namespace Deskizr.Test.Integration.Users;

/// <summary>
/// Roadmap item P-006 on the API, through its real entry point and container on a real database: a visitor registers
/// (<c>UserController.cs:68-112</c>): the form's rules, a user name and an e-mail address used once, the default new user roles (always
/// TdPendingUsers), the session of the new user for the browser session, the e-mail notification settings; refused while registration is
/// off (DEV-9). The in-process twin of the parity tests, for the mutation check, and the cases a browser on the parity run cannot reach.
/// </summary>
public sealed class TicketDeskRegisterApiTests(ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskRegisterApiTests> api)
    : IClassFixture<ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskRegisterApiTests>>, IAsyncLifetime
{
    /// <summary>Each test starts on the original's default settings row, whatever an earlier test of the class wrote there.</summary>
    public async Task InitializeAsync()
    {
        _ = api.Services; // The API's start seeds the four roles.
        await ExecuteAsync(
            """
            DELETE FROM dbo.ApplicationSettings;
            INSERT INTO dbo.ApplicationSettings (ApplicationName, SecuritySettingsJson) VALUES (N'TicketDesk', N'{"DefaultNewUserRoles":["TdPendingUsers"],"DefaultLogonDomain":null}');
            """);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Theory]
    [Trait("Item", "P-006")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task The_sign_in_options_say_whether_registration_is_on(bool on)
    {
        using var client = Registration(on).CreateClient();

        var options = await client.GetFromJsonAsync<SignInOptionsDto>("/api/auth/sign-in-options");

        options.ShouldBe(new SignInOptionsDto(DemoMode: false, RegisterEnabled: on));
    }

    /// <summary>
    /// A registration adds the user with nothing confirmed and lockout on, signs them in for the browser session (a session cookie without
    /// an expiry, the token beside it) and gives them e-mail notification settings on their address and name.
    /// </summary>
    [Fact]
    [Trait("Item", "P-006")]
    public async Task A_registration_adds_the_user_signs_them_in_for_the_browser_session_and_adds_email_notifications()
    {
        using var client = Registration(true).CreateClient();

        using var response = await client.PostAsJsonAsync("/api/auth/register", Form("newbie", "newbie@elsewhere.test", "New Person"));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var session = (await response.Content.ReadFromJsonAsync<SessionDto>())!;
        session.Persistent.ShouldBeFalse();
        var cookie = response.Headers.GetValues("Set-Cookie").ShouldHaveSingleItem();
        cookie.ShouldStartWith($"{ApiIdentitySetup.SessionCookie}={session.Token};");
        cookie.ShouldNotContain("expires", Case.Insensitive);
        using var signedIn = Registration(true).CreateClient();
        signedIn.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.Token);
        var me = (await signedIn.GetFromJsonAsync<CurrentUserDto>("/api/auth/me"))!;
        (me.UserName, me.DisplayName).ShouldBe(("newbie", "New Person"));
        me.Roles.ShouldBe([TicketDeskRoles.PendingUsers]);
        (await ScalarAsync(
            """
            SELECT Email + N'|' + DisplayName + N'|' + CAST(EmailConfirmed AS nvarchar(1)) + N'|' + CAST(LockoutEnabled AS nvarchar(1)) + N'|'
                + CAST(AccessFailedCount AS nvarchar(10)) + N'|' + ISNULL(CONVERT(nvarchar(30), LockoutEndDateUtc), N'') + N'|'
                + CAST(CASE WHEN SecurityStamp IS NULL THEN 0 ELSE 1 END AS nvarchar(1))
            FROM dbo.IdentityUsers WHERE UserName = N'newbie'
            """)).ShouldBe("newbie@elsewhere.test|New Person|0|1|0||1");
        (await ScalarAsync(
            """
            SELECT CAST(s.IsEnabled AS nvarchar(1)) + N'|' + d.DestinationType + N'|' + d.DestinationAddress + N'|' + d.SubscriberName
            FROM notifications.SubscriberPushNotificationSettings s
            JOIN dbo.IdentityUsers u ON u.Id = s.SubscriberId
            JOIN notifications.PushNotificationDestinations d ON d.SubscriberId = s.SubscriberId
            WHERE u.UserName = N'newbie'
            """)).ShouldBe("1|email|newbie@elsewhere.test|New Person");
        (await SignInStatusAsync("newbie", "abcdef")).ShouldBe(HttpStatusCode.OK);
    }

    /// <summary>
    /// The new user's roles are the settings' default new user roles, and always TdPendingUsers, which the original's settings add when
    /// they are read (<c>ApplicationSecuritySetting.cs:41-52</c>); without a settings row, the original's default, TdPendingUsers.
    /// </summary>
    [Theory]
    [Trait("Item", "P-006")]
    [InlineData("roles-default", """{"DefaultNewUserRoles":["TdPendingUsers"],"DefaultLogonDomain":null}""", "TdPendingUsers")]
    [InlineData("roles-internal", """{"DefaultNewUserRoles":["TdInternalUsers"],"DefaultLogonDomain":null}""", "TdInternalUsers,TdPendingUsers")]
    [InlineData("roles-none", null, "TdPendingUsers")]
    [InlineData("roles-unset", """{"DefaultLogonDomain":null}""", "TdPendingUsers")]
    public async Task The_new_user_gets_the_default_new_user_roles_and_always_the_pending_role(string userName, string? securitySettings, string expected)
    {
        using var host = Registration(true);
        using var client = host.CreateClient();
        await ExecuteAsync(securitySettings is null
            ? "DELETE FROM dbo.ApplicationSettings"
            : $"""
              DELETE FROM dbo.ApplicationSettings;
              INSERT INTO dbo.ApplicationSettings (ApplicationName, SecuritySettingsJson) VALUES (N'TicketDesk', N'{securitySettings}');
              """);

        using var response = await client.PostAsJsonAsync("/api/auth/register", Form(userName, userName + "@elsewhere.test", "Roles User"));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ScalarAsync($"""
            SELECT STRING_AGG(r.Name, N',') WITHIN GROUP (ORDER BY r.Name)
            FROM dbo.IdentityUserRoles ur JOIN dbo.IdentityRoles r ON r.Id = ur.RoleId JOIN dbo.IdentityUsers u ON u.Id = ur.UserId
            WHERE u.UserName = N'{userName}'
            """)).ShouldBe(expected);
    }

    /// <summary>
    /// A default new user role that does not exist fails as ASP.NET Identity 2's <c>AddToRolesAsync</c> does: an error (500 without detail)
    /// and nobody added.
    /// </summary>
    [Fact]
    [Trait("Item", "P-006")]
    public async Task A_default_role_that_does_not_exist_is_an_error_and_nobody_is_added()
    {
        using var host = Registration(true);
        using var client = host.CreateClient();
        await ExecuteAsync(
            """
            DELETE FROM dbo.ApplicationSettings;
            INSERT INTO dbo.ApplicationSettings (ApplicationName, SecuritySettingsJson) VALUES (N'TicketDesk', N'{"DefaultNewUserRoles":["TdNoSuchRole"]}');
            """);
        var users = await CountAsync("SELECT COUNT(*) FROM dbo.IdentityUsers");

        using var response = await client.PostAsJsonAsync("/api/auth/register", Form("no-role", "no-role@elsewhere.test", "No Role"));

        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        (await CountAsync("SELECT COUNT(*) FROM dbo.IdentityUsers")).ShouldBe(users);
    }

    /// <summary>A user name and an e-mail address another user has are both refused, in that order; nobody is added.</summary>
    [Theory]
    [Trait("Item", "P-006")]
    [InlineData("taken", "other@elsewhere.test", new[] { "Name taken is already taken." })]
    [InlineData("other", "taken@elsewhere.test", new[] { "Email 'taken@elsewhere.test' is already taken." })]
    [InlineData("TAKEN", "TAKEN@elsewhere.test", new[] { "Name TAKEN is already taken.", "Email 'TAKEN@elsewhere.test' is already taken." })]
    public async Task A_taken_user_name_or_email_address_is_refused(string userName, string email, string[] expected)
    {
        using var client = Registration(true).CreateClient();
        (await client.PostAsJsonAsync("/api/auth/register", Form("taken", "taken@elsewhere.test", "Taken"))).Dispose();
        var users = await CountAsync("SELECT COUNT(*) FROM dbo.IdentityUsers");

        using var response = await client.PostAsJsonAsync("/api/auth/register", Form(userName, email, "Someone"));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await MessagesAsync(response)).ShouldBe(expected);
        (await CountAsync("SELECT COUNT(*) FROM dbo.IdentityUsers")).ShouldBe(users);
    }

    [Theory]
    [Trait("Item", "P-006")]
    [InlineData(null, null, null, null, null, new[] { "The Username field is required.", "The Email field is required.", "The Password field is required.", "The Display Name field is required." })]
    [InlineData("rules", "not-an-address", "abc", "abd", "Rules", new[] { "The Email field is not a valid e-mail address.", "The Password must be at least 6 characters long.", "The password and confirmation password do not match." })]
    public async Task A_form_the_rules_refuse_answers_400_with_each_message(string? userName, string? email, string? password, string? confirmPassword, string? displayName, string[] expected)
    {
        using var client = Registration(true).CreateClient();

        using var response = await client.PostAsJsonAsync("/api/auth/register",
            new Register { UserName = userName, Email = email, Password = password, ConfirmPassword = confirmPassword, DisplayName = displayName });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await MessagesAsync(response)).ShouldBe(expected, ignoreOrder: true);
    }

    /// <summary>While registration is off, the post is refused as the page is (DEV-9; the original's post does not check it), and nobody is added.</summary>
    [Fact]
    [Trait("Item", "P-006")]
    [Trait("Deviation", "DEV-9")]
    public async Task While_registration_is_off_a_registration_is_refused()
    {
        using var client = Registration(false).CreateClient();
        var users = await CountAsync("SELECT COUNT(*) FROM dbo.IdentityUsers");

        using var response = await client.PostAsJsonAsync("/api/auth/register", Form("refused", "refused@elsewhere.test", "Refused"));

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await CountAsync("SELECT COUNT(*) FROM dbo.IdentityUsers")).ShouldBe(users);
    }

    private static Register Form(string userName, string email, string displayName) =>
        new() { UserName = userName, Email = email, Password = "abcdef", ConfirmPassword = "abcdef", DisplayName = displayName };

    private WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program> Registration(bool on) =>
        api.WithWebHostBuilder(builder => builder.UseSetting("TicketDesk:RegisterEnabled", on ? "true" : "false"));

    private async Task<HttpStatusCode> SignInStatusAsync(string userName, string password)
    {
        using var client = api.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/auth/sign-in", new SignIn { UserNameOrEmail = userName, Password = password });
        return response.StatusCode;
    }

    /// <summary>The messages of a refusal: the problem's field errors, in their order, or else its title.</summary>
    private static async Task<string[]> MessagesAsync(HttpResponseMessage response)
    {
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return problem.RootElement.TryGetProperty("errors", out var errors)
            ? [.. errors.EnumerateObject().SelectMany(field => field.Value.EnumerateArray()).Select(message => message.GetString()!)]
            : [problem.RootElement.GetProperty("title").GetString()!];
    }

    private async Task ExecuteAsync(string sql)
    {
        await using var connection = new SqlConnection(api.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }

    private async Task<string?> ScalarAsync(string sql)
    {
        await using var connection = new SqlConnection(api.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        return await command.ExecuteScalarAsync() as string;
    }

    private async Task<int> CountAsync(string sql)
    {
        await using var connection = new SqlConnection(api.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        return (int)(await command.ExecuteScalarAsync())!;
    }
}
