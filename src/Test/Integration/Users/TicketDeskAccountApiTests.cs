using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Users.Handlers.ChangeOwnPassword;
using Deskizr.Application.Users.Handlers.EditOwnProfile;
using Deskizr.Application.Users.Queries.GetOwnProfile;
using Deskizr.Contracts.Users;
using Deskizr.Host.TicketDesk.Api.Identity;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Deskizr.Test.Integration.Users;

/// <summary>
/// Roadmap item P-005 on the API, through its real entry point and container on a real database: the signed-in user's profile, the
/// password change (refused in demo mode; outside it, the current password checked, the new one set, the session kept for the browser
/// session and the user's other sessions ended), and the profile's post (refused without the user name the original's model requires;
/// with one, refused for a demo user in demo mode, otherwise saved with the user's e-mail notification address). The in-process twin of
/// the parity tests, for the mutation check, and the cases outside demo mode, which a browser on the parity run cannot reach.
/// </summary>
public sealed class TicketDeskAccountApiTests(ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskAccountApiTests> api)
    : IClassFixture<ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskAccountApiTests>>
{
    private const string Password = "secret5";

    [Fact]
    [Trait("Item", "P-005")]
    public async Task The_profile_is_the_signed_in_users_user_name_email_and_display_name()
    {
        await AddUserAsync("profile", "profile@elsewhere.test", "Profile User");
        using var client = await SignedInClientAsync(api, "profile");

        using var response = await client.GetAsync("/api/account/profile");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<ProfileDto>()).ShouldBe(new ProfileDto("profile", "profile@elsewhere.test", "Profile User"));
    }

    [Theory]
    [Trait("Item", "P-005")]
    [InlineData("demo-own", Password)]
    [InlineData("demo-wrong", "not-the-password")]
    public async Task In_demo_mode_a_password_change_is_refused_whatever_the_current_password_and_the_password_stays(string userName, string oldPassword)
    {
        await AddUserAsync(userName, userName + "@elsewhere.test", "Demo Mode User");
        using var host = DemoMode(true);
        using var client = await SignedInClientAsync(host, userName);
        var hashBefore = await PasswordHashAsync(userName);

        using var response = await client.PostAsJsonAsync("/api/account/change-password", Passwords(oldPassword, "abcdefg"));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await MessagesAsync(response)).ShouldBe(["Unable to change profile details for demo user."]);
        (await PasswordHashAsync(userName)).ShouldBe(hashBefore);
    }

    [Fact]
    [Trait("Item", "P-005")]
    public async Task A_wrong_current_password_is_refused_as_incorrect()
    {
        await AddUserAsync("wrong-current", "wrong-current@elsewhere.test", "Wrong Current");
        using var client = await SignedInClientAsync(api, "wrong-current");
        var hashBefore = await PasswordHashAsync("wrong-current");

        using var response = await client.PostAsJsonAsync("/api/account/change-password", Passwords("not-the-password", "abcdefg"));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await MessagesAsync(response)).ShouldBe(["Incorrect password."]);
        (await PasswordHashAsync("wrong-current")).ShouldBe(hashBefore);
    }

    [Theory]
    [Trait("Item", "P-005")]
    [InlineData(null, null, null, new[] { "The Current password field is required.", "The New password field is required." })]
    [InlineData(Password, "abc", "abc", new[] { "The New password must be at least 6 characters long." })]
    [InlineData(Password, "abcdefg", "abcdefh", new[] { "The new password and confirmation password do not match." })]
    public async Task A_change_password_form_the_rules_refuse_answers_400_with_each_message(string? oldPassword, string? newPassword, string? confirmPassword, string[] expected)
    {
        await AddUserAsync("form-rules", "form-rules@elsewhere.test", "Form Rules");
        using var client = await SignedInClientAsync(api, "form-rules");

        using var response = await client.PostAsJsonAsync("/api/account/change-password",
            new ChangePassword { OldPassword = oldPassword, NewPassword = newPassword, ConfirmPassword = confirmPassword });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await MessagesAsync(response)).ShouldBe(expected, ignoreOrder: true);
    }

    /// <summary>
    /// Outside demo mode the password is changed and the user signed in again for the browser session (<c>AccountController.cs:65-75</c>):
    /// the new password signs in, the old one no longer; the session of the change goes on, no longer remembered; the user's other
    /// sessions end with the new security stamp.
    /// </summary>
    [Fact]
    [Trait("Item", "P-005")]
    public async Task A_password_change_sets_the_new_password_keeps_the_session_for_the_browser_session_and_ends_the_others()
    {
        await AddUserAsync("changer", "changer@elsewhere.test", "Changer");
        var other = await TokenAsync(api, "changer", Password, rememberMe: false);
        var token = await TokenAsync(api, "changer", Password, rememberMe: true);
        using var client = BearerClient(api, token);

        using var response = await client.PostAsJsonAsync("/api/account/change-password", Passwords(Password, "abcdefg"));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var session = (await response.Content.ReadFromJsonAsync<SessionDto>())!;
        session.Token.ShouldBe(token);
        session.Persistent.ShouldBeFalse();
        var cookie = response.Headers.GetValues("Set-Cookie").ShouldHaveSingleItem();
        cookie.ShouldStartWith($"{ApiIdentitySetup.SessionCookie}={token};");
        cookie.ShouldNotContain("expires", Case.Insensitive);
        (await client.GetAsync("/api/auth/me")).StatusCode.ShouldBe(HttpStatusCode.OK);
        using (var otherClient = BearerClient(api, other))
        {
            (await otherClient.GetAsync("/api/auth/me")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        }

        (await SignInAsync(api, "changer", "abcdefg", rememberMe: false)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await SignInAsync(api, "changer", Password, rememberMe: false)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    /// <summary>The profile form posts no user name, which the original's model requires: the post is refused and nothing changes.</summary>
    [Theory]
    [Trait("Item", "P-005")]
    [InlineData("no-name", false)]
    [InlineData("no-name-demo", true)]
    public async Task A_profile_post_without_a_user_name_is_refused_as_the_username_field_is_required(string userName, bool demoMode)
    {
        await AddUserAsync(userName, userName + "@elsewhere.test", "No Name");
        using var host = DemoMode(demoMode);
        using var client = await SignedInClientAsync(host, userName);

        using var response = await client.PostAsJsonAsync("/api/account/edit-profile",
            new EditProfile { Email = "changed@elsewhere.test", DisplayName = "Changed" });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await MessagesAsync(response)).ShouldBe(["The Username field is required."]);
        (await ProfileAsync(userName)).ShouldBe($"{userName}@elsewhere.test|No Name");
    }

    [Theory]
    [Trait("Item", "P-005")]
    [InlineData(null, null, new[] { "The Email field is required.", "The Display Name field is required." })]
    [InlineData("not-an-address", "Shown", new[] { "The Email field is not a valid e-mail address." })]
    public async Task A_profile_post_the_rules_refuse_answers_400_with_each_message(string? email, string? displayName, string[] expected)
    {
        await AddUserAsync("profile-rules", "profile-rules@elsewhere.test", "Profile Rules");
        using var client = await SignedInClientAsync(api, "profile-rules");

        using var response = await client.PostAsJsonAsync("/api/account/edit-profile",
            new EditProfile { UserName = "profile-rules", Email = email, DisplayName = displayName });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await MessagesAsync(response)).ShouldBe(expected, ignoreOrder: true);
    }

    /// <summary>In demo mode a user whose e-mail address ends in @example.com, whatever its case, cannot change the profile; another can.</summary>
    [Theory]
    [Trait("Item", "P-005")]
    [InlineData("demo-example", "demo-example@Example.COM", HttpStatusCode.BadRequest, "demo-example@Example.COM|Demo Profile")]
    [InlineData("demo-elsewhere", "demo-elsewhere@elsewhere.test", HttpStatusCode.NoContent, "demo-elsewhere@changed.test|Changed")]
    public async Task In_demo_mode_a_demo_user_cannot_change_the_profile(string userName, string email, HttpStatusCode expected, string profile)
    {
        await AddNotificationSettingsAsync(await AddUserAsync(userName, email, "Demo Profile"));
        using var host = DemoMode(true);
        using var client = await SignedInClientAsync(host, userName);

        using var response = await client.PostAsJsonAsync("/api/account/edit-profile",
            new EditProfile { UserName = userName, Email = userName + "@changed.test", DisplayName = "Changed" });

        response.StatusCode.ShouldBe(expected);
        (await ProfileAsync(userName)).ShouldBe(profile);
    }

    [Fact]
    [Trait("Item", "P-005")]
    public async Task A_demo_users_refusal_names_the_demo_user()
    {
        await AddUserAsync("demo-message", "demo-message@example.com", "Demo Message");
        using var host = DemoMode(true);
        using var client = await SignedInClientAsync(host, "demo-message");

        using var response = await client.PostAsJsonAsync("/api/account/edit-profile",
            new EditProfile { UserName = "demo-message", Email = "demo-message@example.com", DisplayName = "Changed" });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await MessagesAsync(response)).ShouldBe(["Unable to change profile details for demo user."]);
    }

    /// <summary>
    /// A saved profile changes the e-mail address and the display name, never the user name; the layout's name follows at once; the
    /// e-mail notification destination of the old address takes the new one and the new name (<c>AccountController.cs:128-142</c>).
    /// </summary>
    [Fact]
    [Trait("Item", "P-005")]
    public async Task A_saved_profile_changes_the_email_and_display_name_and_the_email_notification_destination()
    {
        var id = await AddUserAsync("saver", "saver@elsewhere.test", "Saver");
        await AddNotificationSettingsAsync(id, ("email", "saver@elsewhere.test"), ("email", "second@elsewhere.test"));
        using var client = await SignedInClientAsync(api, "saver");

        using var response = await client.PostAsJsonAsync("/api/account/edit-profile",
            new EditProfile { UserName = "someone-else", Email = "saved@elsewhere.test", DisplayName = "Saved Name" });

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await ProfileAsync("saver")).ShouldBe("saved@elsewhere.test|Saved Name");
        (await client.GetFromJsonAsync<CurrentUserDto>("/api/auth/me"))!.DisplayName.ShouldBe("Saved Name");
        (await DestinationsAsync(id)).ShouldBe(["email saved@elsewhere.test Saved Name", "email second@elsewhere.test "]);
    }

    [Fact]
    [Trait("Item", "P-005")]
    public async Task A_saved_profile_adds_an_email_destination_when_none_has_the_old_address()
    {
        var id = await AddUserAsync("adder", "adder@elsewhere.test", "Adder");
        await AddNotificationSettingsAsync(id, ("email", "unrelated@elsewhere.test"));
        using var client = await SignedInClientAsync(api, "adder");

        using var response = await client.PostAsJsonAsync("/api/account/edit-profile",
            new EditProfile { UserName = "adder", Email = "added@elsewhere.test", DisplayName = "Added" });

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await DestinationsAsync(id)).ShouldBe(["email unrelated@elsewhere.test ", "email added@elsewhere.test Added"]);
    }

    /// <summary>
    /// The original saves the profile and then reads the notification settings without a check: a user without them gets the profile
    /// saved and an error (<c>AccountController.cs:112-131</c>).
    /// </summary>
    [Fact]
    [Trait("Item", "P-005")]
    public async Task A_saved_profile_of_a_user_without_notification_settings_is_saved_and_answers_500()
    {
        await AddUserAsync("unsubscribed", "unsubscribed@elsewhere.test", "Unsubscribed");
        using var client = await SignedInClientAsync(api, "unsubscribed");

        using var response = await client.PostAsJsonAsync("/api/account/edit-profile",
            new EditProfile { UserName = "unsubscribed", Email = "still-saved@elsewhere.test", DisplayName = "Still Saved" });

        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        (await ProfileAsync("unsubscribed")).ShouldBe("still-saved@elsewhere.test|Still Saved");
    }

    /// <summary>ASP.NET Identity 2's user validator with <c>RequireUniqueEmail</c> (<c>TicketDeskUserManager.cs:52-56</c>).</summary>
    [Fact]
    [Trait("Item", "P-005")]
    public async Task A_profile_with_the_email_address_of_another_user_is_refused()
    {
        await AddUserAsync("taken-owner", "taken@elsewhere.test", "Taken Owner");
        await AddUserAsync("taker", "taker@elsewhere.test", "Taker");
        using var client = await SignedInClientAsync(api, "taker");

        using var response = await client.PostAsJsonAsync("/api/account/edit-profile",
            new EditProfile { UserName = "taker", Email = "taken@elsewhere.test", DisplayName = "Taker" });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await MessagesAsync(response)).ShouldBe(["Email 'taken@elsewhere.test' is already taken."]);
        (await ProfileAsync("taker")).ShouldBe("taker@elsewhere.test|Taker");
    }

    /// <summary>A user gone since the session was checked: each use case answers not found, never a change.</summary>
    [Fact]
    [Trait("Item", "P-005")]
    public async Task The_use_cases_answer_not_found_for_a_user_who_is_gone()
    {
        using var scope = api.Services.CreateScope();
        var gone = Guid.NewGuid().ToString();
        var notFound = Error.NotFound("No signed-in user.");

        (await scope.ServiceProvider.GetRequiredService<IGetOwnProfileQuery>().Execute(new GetOwnProfile(gone), CancellationToken.None))
            .Match(_ => (Error?)null, error => error).ShouldBe(notFound);
        (await scope.ServiceProvider.GetRequiredService<IChangeOwnPasswordHandler>().Handle(new ChangeOwnPassword(gone, "no-session", Password, "abcdefg", DemoMode: false), CancellationToken.None))
            .Match(_ => (Error?)null, error => error).ShouldBe(notFound);
        (await scope.ServiceProvider.GetRequiredService<IEditOwnProfileHandler>().Handle(new EditOwnProfile(gone, "gone@elsewhere.test", "Gone", DemoMode: false), CancellationToken.None))
            .Match(_ => (Error?)null, error => error).ShouldBe(notFound);
    }

    private static ChangePassword Passwords(string oldPassword, string newPassword) =>
        new() { OldPassword = oldPassword, NewPassword = newPassword, ConfirmPassword = newPassword };

    private WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program> DemoMode(bool on) =>
        api.WithWebHostBuilder(builder => builder.UseSetting("TicketDesk:DemoModeEnabled", on ? "true" : "false"));

    private static async Task<HttpResponseMessage> SignInAsync(WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program> host, string userName, string password, bool rememberMe)
    {
        using var client = host.CreateClient();
        return await client.PostAsJsonAsync("/api/auth/sign-in", new SignIn { UserNameOrEmail = userName, Password = password, RememberMe = rememberMe });
    }

    private static async Task<string> TokenAsync(WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program> host, string userName, string password, bool rememberMe)
    {
        using var response = await SignInAsync(host, userName, password, rememberMe);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<SessionDto>())!.Token;
    }

    private static HttpClient BearerClient(WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program> host, string token)
    {
        var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static async Task<HttpClient> SignedInClientAsync(WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program> host, string userName) =>
        BearerClient(host, await TokenAsync(host, userName, Password, rememberMe: false));

    /// <summary>The messages of a refusal: the problem's field errors, in their order, or else its title.</summary>
    private static async Task<string[]> MessagesAsync(HttpResponseMessage response)
    {
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return problem.RootElement.TryGetProperty("errors", out var errors)
            ? [.. errors.EnumerateObject().SelectMany(field => field.Value.EnumerateArray()).Select(message => message.GetString()!)]
            : [problem.RootElement.GetProperty("title").GetString()!];
    }

    /// <summary>A user with the password <see cref="Password"/>, its id; the one there already for a user name a row of a theory added before.</summary>
    private async Task<string> AddUserAsync(string userName, string email, string displayName)
    {
        _ = api.Services; // The API's start seeds the four roles.
        var id = Guid.NewGuid().ToString();
        var hash = new PasswordHasher<object>().HashPassword(new object(), Password);
        await ExecuteAsync($"""
            IF NOT EXISTS (SELECT 1 FROM dbo.IdentityUsers WHERE UserName = N'{userName}')
            BEGIN
                INSERT INTO dbo.IdentityUsers (Id, DisplayName, Email, EmailConfirmed, PasswordHash, SecurityStamp, PhoneNumber, PhoneNumberConfirmed,
                    TwoFactorEnabled, LockoutEndDateUtc, LockoutEnabled, AccessFailedCount, UserName)
                VALUES (N'{id}', N'{displayName}', N'{email}', 0, N'{hash}', CONVERT(nvarchar(128), NEWID()), NULL, 0, 0, NULL, 1, 0, N'{userName}');
                INSERT INTO dbo.IdentityUserRoles (UserId, RoleId) SELECT N'{id}', Id FROM dbo.IdentityRoles WHERE Name = N'{TicketDeskRoles.InternalUsers}';
            END
            """);
        return await ScalarAsync($"SELECT Id FROM dbo.IdentityUsers WHERE UserName = N'{userName}'");
    }

    private async Task AddNotificationSettingsAsync(string userId, params (string Type, string Address)[] destinations)
    {
        await ExecuteAsync($"INSERT INTO notifications.SubscriberPushNotificationSettings (SubscriberId, IsEnabled) VALUES (N'{userId}', 1)");
        foreach (var (type, address) in destinations)
        {
            await ExecuteAsync($"""
                INSERT INTO notifications.PushNotificationDestinations (SubscriberName, DestinationAddress, DestinationType, SubscriberId)
                VALUES (NULL, N'{address}', N'{type}', N'{userId}')
                """);
        }
    }

    private Task<string> PasswordHashAsync(string userName) => ScalarAsync($"SELECT PasswordHash FROM dbo.IdentityUsers WHERE UserName = N'{userName}'");

    private Task<string> ProfileAsync(string userName) => ScalarAsync($"SELECT Email + N'|' + DisplayName FROM dbo.IdentityUsers WHERE UserName = N'{userName}'");

    private async Task<string[]> DestinationsAsync(string userId)
    {
        await using var connection = new SqlConnection(api.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = $"""
            SELECT DestinationType + N' ' + DestinationAddress + N' ' + ISNULL(SubscriberName, N'')
            FROM notifications.PushNotificationDestinations WHERE SubscriberId = N'{userId}' ORDER BY DestinationId
            """;
        var rows = new List<string>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            rows.Add(reader.GetString(0));
        }

        return [.. rows];
    }

    private async Task ExecuteAsync(string sql)
    {
        await using var connection = new SqlConnection(api.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }

    private async Task<string> ScalarAsync(string sql)
    {
        await using var connection = new SqlConnection(api.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        return (string)(await command.ExecuteScalarAsync())!;
    }
}
