using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using Deskizr.Contracts.Users;
using Deskizr.Host.TicketDesk.Api.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Shouldly;

namespace Deskizr.Test.Integration.Users;

/// <summary>
/// Roadmap item P-004 on the API, through its real entry point and container on a real database: sign-in, the session's cookie and
/// bearer value, lockout, the version 2 hash read and hashed again (DEV-6), sign-out, and every role against every role list of
/// <c>TdAuthorize</c>. The in-process twin of the parity tests, for the mutation check; the cases a browser cannot see.
/// </summary>
public sealed class TicketDeskAuthApiTests(ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskAuthApiTests> api)
    : IClassFixture<ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskAuthApiTests>>
{
    private const string Password = "secret5";

    /// <summary>An origin the API does not allow.</summary>
    private const string ForeignOrigin = "https://elsewhere.example";

    /// <summary>The local client's origin, which the API allows in Development.</summary>
    private const string ClientOrigin = "https://localhost:7070";

    [Fact]
    [Trait("Item", "P-004")]
    public async Task Signing_in_answers_the_session_and_sets_an_http_only_secure_cross_site_cookie_for_the_browser_session()
    {
        await AddUserAsync("cookie", "cookie@example.com", "Cookie User", TicketDeskRoles.InternalUsers);

        using var response = await SignInAsync("cookie", Password, rememberMe: false);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var session = (await response.Content.ReadFromJsonAsync<SessionDto>())!;
        session.Persistent.ShouldBeFalse();
        session.Expires.ShouldBe(api.Clock.Now.AddDays(14));
        var cookie = response.Headers.GetValues("Set-Cookie").ShouldHaveSingleItem();
        cookie.ShouldStartWith($"{ApiIdentitySetup.SessionCookie}={session.Token};");
        cookie.ShouldContain("path=/", Case.Insensitive);
        cookie.ShouldContain("secure", Case.Insensitive);
        cookie.ShouldContain("samesite=none", Case.Insensitive);
        cookie.ShouldContain("httponly", Case.Insensitive);
        cookie.ShouldNotContain("expires", Case.Insensitive);
    }

    [Fact]
    [Trait("Item", "P-004")]
    public async Task Remember_me_makes_the_cookie_last_fourteen_days()
    {
        await AddUserAsync("remember", "remember@example.com", "Remember User", TicketDeskRoles.InternalUsers);

        using var response = await SignInAsync("remember", Password, rememberMe: true);

        (await response.Content.ReadFromJsonAsync<SessionDto>())!.Persistent.ShouldBeTrue();
        response.Headers.GetValues("Set-Cookie").ShouldHaveSingleItem()
            .ShouldContain($"expires={api.Clock.Now.AddDays(14).ToString("R", System.Globalization.CultureInfo.InvariantCulture)}", Case.Insensitive);
    }

    [Theory]
    [Trait("Item", "P-004")]
    [InlineData("bearer", true)]
    [InlineData("cookie", false)]
    public async Task The_session_token_signs_the_request_in_as_bearer_value_or_as_cookie(string userName, bool asBearer)
    {
        await AddUserAsync(userName + "-me", userName + "-me@example.com", "Me User", TicketDeskRoles.HelpDeskUsers, TicketDeskRoles.InternalUsers);
        var token = await TokenAsync(userName + "-me");

        using var response = await MeAsync(token, asBearer);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var me = (await response.Content.ReadFromJsonAsync<CurrentUserDto>())!;
        me.UserName.ShouldBe(userName + "-me");
        me.DisplayName.ShouldBe("Me User");
        me.Roles.Order().ShouldBe([TicketDeskRoles.HelpDeskUsers, TicketDeskRoles.InternalUsers]);
    }

    [Theory]
    [Trait("Item", "P-004")]
    [InlineData(null)]
    [InlineData("not-a-session")]
    public async Task Who_is_signed_in_answers_401_without_a_valid_session(string? token)
    {
        using var response = await MeAsync(token, asBearer: true);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    [Trait("Item", "P-004")]
    public async Task Sign_out_ends_the_session_and_deletes_the_cookie()
    {
        await AddUserAsync("leaving", "leaving@example.com", "Leaving User", TicketDeskRoles.InternalUsers);
        var token = await TokenAsync("leaving");
        using var client = api.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/sign-out");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var signedOut = await client.SendAsync(request);

        signedOut.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        signedOut.Headers.GetValues("Set-Cookie").ShouldHaveSingleItem().ShouldStartWith($"{ApiIdentitySetup.SessionCookie}=;");
        (await MeAsync(token, asBearer: true)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await MeAsync(token, asBearer: false)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    [Trait("Item", "P-004")]
    public async Task Sign_out_without_a_session_answers_401()
    {
        using var client = api.CreateClient();

        using var response = await client.PostAsync("/api/auth/sign-out", JsonContent.Create(new { }));

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    [Trait("Item", "P-004")]
    public async Task A_session_slides_fourteen_days_from_its_last_use_and_ends_after_fourteen_days_unused()
    {
        await AddUserAsync("sliding", "sliding@example.com", "Sliding User", TicketDeskRoles.InternalUsers);
        var token = await TokenAsync("sliding");

        api.Clock.Advance(TimeSpan.FromDays(10));
        (await MeAsync(token, asBearer: true)).StatusCode.ShouldBe(HttpStatusCode.OK);
        api.Clock.Advance(TimeSpan.FromDays(10));
        (await MeAsync(token, asBearer: true)).StatusCode.ShouldBe(HttpStatusCode.OK);
        api.Clock.Advance(TimeSpan.FromDays(14));

        (await MeAsync(token, asBearer: true)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    [Trait("Item", "P-004")]
    public async Task A_new_security_stamp_ends_the_users_sessions()
    {
        await AddUserAsync("stamped", "stamped@example.com", "Stamped User", TicketDeskRoles.InternalUsers);
        var token = await TokenAsync("stamped");

        await ExecuteAsync("UPDATE dbo.IdentityUsers SET SecurityStamp = NEWID() WHERE UserName = N'stamped'");

        (await MeAsync(token, asBearer: true)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [Trait("Item", "P-004")]
    [InlineData("by-name", "by-name")]
    [InlineData("by-email", "BY-EMAIL@example.com")]
    public async Task A_user_signs_in_by_user_name_or_by_e_mail_address_whatever_the_case(string userName, string signInAs)
    {
        await AddUserAsync(userName, userName + "@example.com", "Some User", TicketDeskRoles.InternalUsers);

        using var response = await SignInAsync(signInAs, Password, rememberMe: false);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Theory]
    [Trait("Item", "P-004")]
    [InlineData("wrong-password", "wrong-password@example.com", "not-the-password")]
    [InlineData("unknown", "unknown@example.com", Password)]
    public async Task A_wrong_password_or_user_answers_400_invalid_login_attempt(string userName, string signInAs, string password)
    {
        await AddUserAsync(userName, "x-" + userName + "@example.com", "Some User", TicketDeskRoles.InternalUsers);

        using var response = await SignInAsync(signInAs, password, rememberMe: false);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).ShouldContain("Invalid login attempt.");
        response.Headers.Contains("Set-Cookie").ShouldBeFalse();
    }

    [Fact]
    [Trait("Item", "P-004")]
    public async Task A_missing_field_answers_400_with_its_required_message()
    {
        using var client = api.CreateClient();

        using var response = await client.PostAsJsonAsync("/api/auth/sign-in", new { userNameOrEmail = "", password = "" });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadAsStringAsync();
        body.ShouldContain("The Username / Email field is required.");
        body.ShouldContain("The Password field is required.");
    }

    /// <summary>
    /// Five failures lock out for five minutes (an attempt by e-mail address counts one); the right password is refused meanwhile;
    /// after five minutes it signs in.
    /// </summary>
    [Fact]
    [Trait("Item", "P-004")]
    public async Task Five_failures_lock_the_account_out_for_five_minutes()
    {
        await AddUserAsync("locking", "locking@example.com", "Locking User", TicketDeskRoles.InternalUsers);
        (await SignInAsync("locking", "bad", false)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await SignInAsync("locking", "bad", false)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await SignInAsync("locking@example.com", "bad", false)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await SignInAsync("locking", "bad", false)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        using var locked = await SignInAsync("locking", "bad", false);

        locked.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await locked.Content.ReadAsStringAsync()).ShouldContain("Your account has been locked out.");
        (await SignInAsync("locking", Password, false)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        api.Clock.Advance(TimeSpan.FromMinutes(5));
        (await SignInAsync("locking", Password, false)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        api.Clock.Advance(TimeSpan.FromSeconds(1));
        (await SignInAsync("locking", Password, false)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    [Trait("Item", "P-004")]
    public async Task A_right_password_forgets_the_earlier_failures()
    {
        await AddUserAsync("forgiven", "forgiven@example.com", "Forgiven User", TicketDeskRoles.InternalUsers);
        (await SignInAsync("forgiven", "bad", false)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        (await SignInAsync("forgiven", Password, false)).StatusCode.ShouldBe(HttpStatusCode.OK);

        (await ScalarAsync<int>("SELECT AccessFailedCount FROM dbo.IdentityUsers WHERE UserName = N'forgiven'")).ShouldBe(0);
    }

    [Fact]
    [Trait("Item", "P-004")]
    public async Task A_version_2_hash_of_the_original_signs_in_and_is_hashed_again_in_the_current_format()
    {
        await AddUserAsync("legacy", "legacy@example.com", "Legacy User", TicketDeskRoles.InternalUsers);
        var v2 = new PasswordHasher<object>(Options.Create(new PasswordHasherOptions { CompatibilityMode = PasswordHasherCompatibilityMode.IdentityV2 }))
            .HashPassword(new object(), Password);
        await ExecuteAsync($"UPDATE dbo.IdentityUsers SET PasswordHash = N'{v2}' WHERE UserName = N'legacy'");

        (await SignInAsync("legacy", Password, false)).StatusCode.ShouldBe(HttpStatusCode.OK);

        var hash = await ScalarAsync<string>("SELECT PasswordHash FROM dbo.IdentityUsers WHERE UserName = N'legacy'");
        Convert.FromBase64String(hash)[0].ShouldBe((byte)0x01);
        (await SignInAsync("legacy", Password, false)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Theory]
    [Trait("Item", "P-004")]
    [InlineData("false", false)]
    [InlineData("true", true)]
    public async Task The_sign_in_page_options_say_whether_the_api_runs_in_demo_mode(string setting, bool demoMode)
    {
        using var host = api.WithWebHostBuilder(builder => builder.UseSetting("TicketDesk:DemoModeEnabled", setting));
        using var client = host.CreateClient();

        (await client.GetFromJsonAsync<SignInOptionsDto>("/api/auth/sign-in-options"))!.DemoMode.ShouldBe(demoMode);
    }

    /// <summary>A remembered session that slid is written again into its cookie, 14 days from now; a session sent as bearer value gets no cookie.</summary>
    [Theory]
    [Trait("Item", "P-004")]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task A_remembered_session_that_slid_renews_its_cookie(bool asBearer, bool renewed)
    {
        var userName = asBearer ? "renew-bearer" : "renew-cookie";
        await AddUserAsync(userName, userName + "@example.com", "Renewing User", TicketDeskRoles.InternalUsers);
        using var signedIn = await SignInAsync(userName, Password, rememberMe: true);
        var token = (await signedIn.Content.ReadFromJsonAsync<SessionDto>())!.Token;
        api.Clock.Advance(TimeSpan.FromMinutes(2));

        using var response = await MeAsync(token, asBearer);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var cookie = response.Headers.TryGetValues("Set-Cookie", out var values) ? values.Single() : null;
        (cookie?.Contains(
            $"expires={api.Clock.Now.AddDays(14).ToString("R", System.Globalization.CultureInfo.InvariantCulture)}", StringComparison.OrdinalIgnoreCase) ?? false)
            .ShouldBe(renewed);
    }

    [Fact]
    [Trait("Item", "P-004")]
    public async Task A_session_not_remembered_keeps_its_browser_session_cookie()
    {
        await AddUserAsync("not-renewed", "not-renewed@example.com", "Plain User", TicketDeskRoles.InternalUsers);
        var token = await TokenAsync("not-renewed");
        api.Clock.Advance(TimeSpan.FromMinutes(2));

        using var response = await MeAsync(token, asBearer: false);

        response.Headers.Contains("Set-Cookie").ShouldBeFalse();
    }

    /// <summary>Every role against every role list of <c>TdAuthorize</c>, on the API's own policies, with the refused case of each.</summary>
    [Theory]
    [Trait("Item", "P-004")]
    [InlineData(TicketDeskPolicies.SignedIn, TicketDeskRoles.Administrators, true)]
    [InlineData(TicketDeskPolicies.SignedIn, TicketDeskRoles.HelpDeskUsers, true)]
    [InlineData(TicketDeskPolicies.SignedIn, TicketDeskRoles.InternalUsers, true)]
    [InlineData(TicketDeskPolicies.SignedIn, TicketDeskRoles.PendingUsers, true)]
    [InlineData(TicketDeskPolicies.SignedIn, null, false)]
    [InlineData(TicketDeskPolicies.TicketUsers, TicketDeskRoles.Administrators, true)]
    [InlineData(TicketDeskPolicies.TicketUsers, TicketDeskRoles.HelpDeskUsers, true)]
    [InlineData(TicketDeskPolicies.TicketUsers, TicketDeskRoles.InternalUsers, true)]
    [InlineData(TicketDeskPolicies.TicketUsers, TicketDeskRoles.PendingUsers, false)]
    [InlineData(TicketDeskPolicies.TicketUsers, null, false)]
    [InlineData(TicketDeskPolicies.Administrators, TicketDeskRoles.Administrators, true)]
    [InlineData(TicketDeskPolicies.Administrators, TicketDeskRoles.HelpDeskUsers, false)]
    [InlineData(TicketDeskPolicies.Administrators, TicketDeskRoles.InternalUsers, false)]
    [InlineData(TicketDeskPolicies.Administrators, TicketDeskRoles.PendingUsers, false)]
    [InlineData(TicketDeskPolicies.Administrators, null, false)]
    public async Task Each_policy_allows_the_roles_of_its_role_list_and_refuses_the_others(string policy, string? role, bool allowed)
    {
        Claim[] claims = role is null ? [] : [new Claim(ClaimTypes.NameIdentifier, "someone"), new Claim(ClaimTypes.Role, role)];
        var user = new ClaimsPrincipal(role is null ? new ClaimsIdentity() : new ClaimsIdentity(claims, ApiIdentitySetup.Scheme));
        using var scope = api.Services.CreateScope();

        var result = await scope.ServiceProvider.GetRequiredService<IAuthorizationService>().AuthorizeAsync(user, policy);

        result.Succeeded.ShouldBe(allowed);
    }

    /// <summary>
    /// DEV-7: a sign-in from another origin is refused with 403, and a sign-in posted as a form with 415, before it is handled: no
    /// session and no cookie, although the credentials are right.
    /// </summary>
    [Theory]
    [Trait("Item", "P-004")]
    [InlineData("refused-origin-in", ForeignOrigin, false, HttpStatusCode.Forbidden)]
    [InlineData("refused-form-in", ClientOrigin, true, HttpStatusCode.UnsupportedMediaType)]
    public async Task A_sign_in_from_another_origin_or_as_a_form_post_is_refused(string userName, string origin, bool asForm, HttpStatusCode refused)
    {
        await AddUserAsync(userName, userName + "@example.com", "Refused User", TicketDeskRoles.InternalUsers);
        using var client = api.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/sign-in") { Content = Body(asForm, userName) };
        request.Headers.Add("Origin", origin);

        using var response = await client.SendAsync(request);

        response.StatusCode.ShouldBe(refused);
        response.Headers.Contains("Set-Cookie").ShouldBeFalse();
    }

    /// <summary>
    /// DEV-7: a sign-out from another origin is refused with 403, and a sign-out posted as a form with 415, before authentication:
    /// the session goes on.
    /// </summary>
    [Theory]
    [Trait("Item", "P-004")]
    [InlineData("refused-origin-out", ForeignOrigin, false, HttpStatusCode.Forbidden)]
    [InlineData("refused-form-out", ClientOrigin, true, HttpStatusCode.UnsupportedMediaType)]
    public async Task A_sign_out_from_another_origin_or_as_a_form_post_is_refused_and_the_session_goes_on(
        string userName, string origin, bool asForm, HttpStatusCode refused)
    {
        await AddUserAsync(userName, userName + "@example.com", "Staying User", TicketDeskRoles.InternalUsers);
        var token = await TokenAsync(userName);
        using var client = api.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/sign-out") { Content = Body(asForm, userName) };
        request.Headers.Add("Origin", origin);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await client.SendAsync(request);

        response.StatusCode.ShouldBe(refused);
        (await MeAsync(token, asBearer: true)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    /// <summary>
    /// An endpoint under a role list's policy (here the administrators', the administration's <c>TdAuthorize</c>) answers 403 to a
    /// signed-in user without the role, never a redirect, and serves an administrator. No endpoint of the API carries a role list
    /// yet (the administration is P-019 and P-020's), so the test adds one, under the API's own scheme and policy.
    /// </summary>
    [Theory]
    [Trait("Item", "P-004")]
    [InlineData("guarded-internal", TicketDeskRoles.InternalUsers, HttpStatusCode.Forbidden)]
    [InlineData("guarded-helpdesk", TicketDeskRoles.HelpDeskUsers, HttpStatusCode.Forbidden)]
    [InlineData("guarded-admin", TicketDeskRoles.Administrators, HttpStatusCode.NoContent)]
    public async Task A_role_protected_endpoint_answers_403_to_a_user_without_the_role(string userName, string role, HttpStatusCode expected)
    {
        await AddUserAsync(userName, userName + "@example.com", "Guarded User", role);
        var token = await TokenAsync(userName);
        using var host = api.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddControllers().AddApplicationPart(typeof(AdministratorsOnlyController).Assembly)));
        using var client = host.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, AdministratorsOnlyController.Route);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await client.SendAsync(request);

        response.StatusCode.ShouldBe(expected);
        response.Headers.Location.ShouldBeNull();
    }

    private static HttpContent Body(bool asForm, string userName) => asForm
        ? new FormUrlEncodedContent(new Dictionary<string, string> { ["UserNameOrEmail"] = userName, ["Password"] = Password })
        : JsonContent.Create(new SignIn { UserNameOrEmail = userName, Password = Password });

    private async Task<HttpResponseMessage> SignInAsync(string userNameOrEmail, string password, bool rememberMe)
    {
        using var client = api.CreateClient();
        return await client.PostAsJsonAsync("/api/auth/sign-in", new SignIn { UserNameOrEmail = userNameOrEmail, Password = password, RememberMe = rememberMe });
    }

    private async Task<string> TokenAsync(string userName)
    {
        using var response = await SignInAsync(userName, Password, rememberMe: false);
        return (await response.Content.ReadFromJsonAsync<SessionDto>())!.Token;
    }

    private async Task<HttpResponseMessage> MeAsync(string? token, bool asBearer)
    {
        using var client = api.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        request.Headers.Authorization = token is not null && asBearer ? new AuthenticationHeaderValue("Bearer", token) : null;
        request.Headers.Add("Cookie", token is not null && !asBearer ? $"{ApiIdentitySetup.SessionCookie}={token}" : "other=1");
        return await client.SendAsync(request);
    }

    private async Task AddUserAsync(string userName, string email, string displayName, params string[] roles)
    {
        _ = api.Services; // The API's start seeds the four roles.
        var hash = new PasswordHasher<object>().HashPassword(new object(), Password);
        await ExecuteAsync($"""
            DECLARE @id nvarchar(128) = CONVERT(nvarchar(128), NEWID());
            INSERT INTO dbo.IdentityUsers (Id, DisplayName, Email, EmailConfirmed, PasswordHash, SecurityStamp, PhoneNumber, PhoneNumberConfirmed,
                TwoFactorEnabled, LockoutEndDateUtc, LockoutEnabled, AccessFailedCount, UserName)
            VALUES (@id, N'{displayName}', N'{email}', 0, N'{hash}', CONVERT(nvarchar(128), NEWID()), NULL, 0, 0, NULL, 1, 0, N'{userName}');
            INSERT INTO dbo.IdentityUserRoles (UserId, RoleId) SELECT @id, Id FROM dbo.IdentityRoles WHERE Name IN (N'{string.Join("', N'", roles)}');
            """);
    }

    private async Task ExecuteAsync(string sql)
    {
        await using var connection = new SqlConnection(api.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }

    private async Task<T> ScalarAsync<T>(string sql)
    {
        await using var connection = new SqlConnection(api.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        return (T)(await command.ExecuteScalarAsync())!;
    }
}
