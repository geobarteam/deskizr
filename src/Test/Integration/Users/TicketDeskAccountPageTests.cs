using System.Net;
using System.Text;
using Bunit;
using Deskizr.Contracts.Users;
using Deskizr.Host.TicketDesk.Client;
using Deskizr.Host.TicketDesk.Client.Users;
using Deskizr.Host.TicketDesk.Client.Users.Pages;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Http;
using NSubstitute;
using Refit;
using Shouldly;

namespace Deskizr.Test.Integration.Users;

/// <summary>
/// P-005: the account pages rendered with bUnit on the client's real registrations (BR-13), only the API clients and the browser faked:
/// the in-process twins of the parity tests, for the mutation check (roadmap Q-6).
/// </summary>
public sealed class TicketDeskAccountPageTests : BunitContext
{
    private readonly IAccountApi _api = Substitute.For<IAccountApi>();
    private readonly IAuthApi _auth;

    public TicketDeskAccountPageTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        _auth = Services.AddFakeAuthApi();
        Services.RemoveAll<IAccountApi>();
        Services.AddSingleton(_api);
        _api.GetProfileAsync(Arg.Any<CancellationToken>()).Returns(new ProfileDto("pat", "pat@elsewhere.test", "Pat Doe"));
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    [Trait("Item", "P-005")]
    public void The_manage_page_links_to_edit_profile_and_change_password_without_a_status_message()
    {
        var cut = Render<ManagePage>();

        One(cut, "legend").TextContent.ShouldBe("Manage your account");
        cut.FindAll("main .container-fluid a.btn").Select(link => $"{link.TextContent.Trim()} {link.GetAttribute("href")}")
            .ShouldBe(["Edit Profile /account/edit-profile", "Change Password /account/change-password"]);
        cut.FindAll(".alert-success").ShouldBeEmpty();
    }

    [Theory]
    [Trait("Item", "P-005")]
    [InlineData("ChangePasswordSuccess", "Your password has been changed.")]
    [InlineData("profilesavesuccess", "Your profile has been updated.")]
    [InlineData("Error", "An error has occurred.")]
    [InlineData("0", "Your password has been changed.")]
    [InlineData("1", "Your profile has been updated.")]
    [InlineData("2", "An error has occurred.")]
    public void The_manage_page_shows_the_status_message_its_address_names(string message, string expected)
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo($"/account/manage?Message={message}");

        var cut = Render<ManagePage>();

        One(cut, ".alert-success").TextContent.ShouldBe(expected);
    }

    [Theory]
    [Trait("Item", "P-005")]
    [InlineData("bogus")]
    [InlineData("7")]
    [InlineData("-1")]
    [InlineData("")]
    public void The_manage_page_shows_no_status_message_for_an_outcome_it_does_not_know(string message)
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo($"/account/manage?Message={message}");

        var cut = Render<ManagePage>();

        One(cut, "legend").TextContent.ShouldBe("Manage your account");
        cut.FindAll(".alert-success").ShouldBeEmpty();
    }

    [Fact]
    [Trait("Item", "P-005")]
    public void The_change_password_form_names_each_field_it_refuses_and_sends_nothing()
    {
        var cut = Render<ChangePasswordPage>();

        One(cut, "form").Submit();

        cut.WaitForAssertion(() => Summary(cut).ShouldBe(["The Current password field is required.", "The New password field is required."]));
        _api.DidNotReceive().ChangePasswordAsync(Arg.Any<ChangePassword>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    [Trait("Item", "P-005")]
    public void The_change_password_page_shows_its_form()
    {
        var cut = Render<ChangePasswordPage>();

        One(cut, "legend").TextContent.ShouldBe("Manage your account");
        One(cut, ".panel-title").TextContent.ShouldBe("Change Password");
        cut.FindAll("form label").Select(label => label.TextContent.Trim()).ShouldBe(["Current password", "New password", "Confirm new password"]);
        cut.FindAll("input[type=password]").Select(input => input.Id).ShouldBe(["OldPassword", "NewPassword", "ConfirmPassword"]);
        One(cut, "button[type=submit]").TextContent.ShouldBe("Change Password");
        One(cut, ".panel-footer a").GetAttribute("href").ShouldBe("/account/manage");
        cut.FindAll(".validation-summary-errors").ShouldBeEmpty();
    }

    [Fact]
    [Trait("Item", "P-005")]
    public void A_refused_password_change_shows_the_apis_message_and_empties_the_form()
    {
        _api.ChangePasswordAsync(Arg.Any<ChangePassword>(), Arg.Any<CancellationToken>())
            .Returns<SessionDto>(_ => throw Problem("""{"title":"Unable to change profile details for demo user.","status":400}"""));
        var cut = Render<ChangePasswordPage>();

        FillPasswords(cut, "123456", "abcdefg", "abcdefg");

        cut.WaitForAssertion(() => Summary(cut).ShouldBe(["Unable to change profile details for demo user."]));
        cut.FindAll("input[type=password]").Select(input => input.GetAttribute("value") ?? string.Empty).ShouldBe(["", "", ""]);
        _api.Received(1).ChangePasswordAsync(new ChangePassword { OldPassword = "123456", NewPassword = "abcdefg", ConfirmPassword = "abcdefg" }, Arg.Any<CancellationToken>());
    }

    [Fact]
    [Trait("Item", "P-005")]
    public void A_password_change_keeps_the_session_and_goes_to_the_manage_page_with_its_message()
    {
        _api.ChangePasswordAsync(Arg.Any<ChangePassword>(), Arg.Any<CancellationToken>())
            .Returns(new SessionDto("token", DateTimeOffset.UtcNow.AddDays(14), Persistent: false));
        _auth.SignedIn(new CurrentUserDto("pat", "Pat Doe", [TicketDeskRoles.InternalUsers]));
        var navigation = Services.GetRequiredService<NavigationManager>();
        var cut = Render<ChangePasswordPage>();

        FillPasswords(cut, "old-one", "abcdefg", "abcdefg");

        cut.WaitForAssertion(() => navigation.Uri.ShouldBe("http://localhost/account/manage?Message=ChangePasswordSuccess"));
        _auth.Received().GetCurrentUserAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    [Trait("Item", "P-005")]
    public void The_edit_profile_page_shows_the_users_email_and_display_name()
    {
        var cut = Render<EditProfilePage>();

        cut.WaitForAssertion(() => One(cut, "#Email").GetAttribute("value").ShouldBe("pat@elsewhere.test"));
        One(cut, "#DisplayName").GetAttribute("value").ShouldBe("Pat Doe");
        One(cut, "legend").TextContent.ShouldBe("Manage your account");
        One(cut, ".panel-title").TextContent.ShouldBe("Account Profile");
        cut.FindAll("form label").Select(label => label.TextContent.Trim()).ShouldBe(["Email", "Display Name"]);
        One(cut, "button[type=submit]").TextContent.ShouldBe("Save");
        One(cut, ".panel-footer a").GetAttribute("href").ShouldBe("/account/manage");
    }

    [Fact]
    [Trait("Item", "P-005")]
    public void The_profile_form_names_each_field_it_refuses_under_the_email_and_in_the_summary_and_sends_nothing()
    {
        var cut = Render<EditProfilePage>();
        cut.WaitForAssertion(() => One(cut, "#Email").GetAttribute("value").ShouldBe("pat@elsewhere.test"));

        FillProfile(cut, string.Empty, string.Empty);

        cut.WaitForAssertion(() => Summary(cut).ShouldBe(["The Email field is required.", "The Display Name field is required."]));
        cut.FindAll(".validation-message").Select(message => message.TextContent).ShouldBe(["The Email field is required."]);
        _api.DidNotReceive().EditProfileAsync(Arg.Any<EditProfile>(), Arg.Any<CancellationToken>());
    }

    /// <summary>
    /// The page posts the signed-in user's user name, read with the profile, so the API's check of the user name passes (DEV-29: the
    /// original's form posts none); a refusal of the API is shown, the values kept.
    /// </summary>
    [Fact]
    [Trait("Item", "P-005")]
    [Trait("Deviation", "DEV-29")]
    public void A_profile_post_sends_the_signed_in_users_user_name_and_shows_the_apis_refusal_with_the_values_kept()
    {
        _api.EditProfileAsync(Arg.Any<EditProfile>(), Arg.Any<CancellationToken>())
            .Returns(_ => throw Problem("""{"title":"One or more validation errors occurred.","status":400,"errors":{"Email":["Unable to change profile details for demo user."]}}"""));
        var cut = Render<EditProfilePage>();
        cut.WaitForAssertion(() => One(cut, "#Email").GetAttribute("value").ShouldBe("pat@elsewhere.test"));

        FillProfile(cut, "new@elsewhere.test", "New Name");

        cut.WaitForAssertion(() => Summary(cut).ShouldBe(["Unable to change profile details for demo user."]));
        One(cut, "#Email").GetAttribute("value").ShouldBe("new@elsewhere.test");
        One(cut, "#DisplayName").GetAttribute("value").ShouldBe("New Name");
        _api.Received(1).EditProfileAsync(new EditProfile { UserName = "pat", Email = "new@elsewhere.test", DisplayName = "New Name" }, Arg.Any<CancellationToken>());
    }

    /// <summary>After the API's refusal, a post the form refuses shows only the form's messages, in the order of the fields.</summary>
    [Fact]
    [Trait("Item", "P-005")]
    public void A_second_save_the_form_refuses_shows_only_the_forms_messages_in_the_order_of_the_fields()
    {
        _api.EditProfileAsync(Arg.Any<EditProfile>(), Arg.Any<CancellationToken>())
            .Returns(_ => throw Problem("""{"title":"One or more validation errors occurred.","status":400,"errors":{"UserName":["The Username field is required."]}}"""));
        var cut = Render<EditProfilePage>();
        cut.WaitForAssertion(() => One(cut, "#Email").GetAttribute("value").ShouldBe("pat@elsewhere.test"));
        FillProfile(cut, "pat@elsewhere.test", "New Name");
        cut.WaitForAssertion(() => Summary(cut).ShouldBe(["The Username field is required."]));

        One(cut, "#DisplayName").Input(string.Empty);
        One(cut, "#Email").Input(string.Empty);
        One(cut, "form").Submit();

        cut.WaitForAssertion(() => Summary(cut).ShouldBe(["The Email field is required.", "The Display Name field is required."]));
    }

    /// <summary>
    /// A field takes what is typed as it is typed, so its message comes then and not when the field loses the focus on the button's
    /// press, where the page would move under the click and lose it (the parity review of 2026-12-11, D-1).
    /// </summary>
    [Fact]
    [Trait("Item", "P-005")]
    public void A_field_takes_what_is_typed_as_it_is_typed()
    {
        var cut = Render<EditProfilePage>();
        cut.WaitForAssertion(() => One(cut, "#Email").GetAttribute("value").ShouldBe("pat@elsewhere.test"));

        Should.NotThrow(() => One(cut, "#Email").Input(string.Empty));

        cut.WaitForAssertion(() => cut.FindAll(".validation-message").Select(message => message.TextContent).ShouldBe(["The Email field is required."]));
    }

    [Fact]
    [Trait("Item", "P-005")]
    public void A_saved_profile_goes_to_the_manage_page_with_its_message_and_the_layout_learns_the_new_name()
    {
        _auth.SignedIn(new CurrentUserDto("pat", "New Name", [TicketDeskRoles.InternalUsers]));
        var navigation = Services.GetRequiredService<NavigationManager>();
        var cut = Render<EditProfilePage>();
        cut.WaitForAssertion(() => One(cut, "#Email").GetAttribute("value").ShouldBe("pat@elsewhere.test"));

        FillProfile(cut, "pat@elsewhere.test", "New Name");

        cut.WaitForAssertion(() => navigation.Uri.ShouldBe("http://localhost/account/manage?Message=ProfileSaveSuccess"));
        _auth.Received().GetCurrentUserAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    [Trait("Item", "P-005")]
    public void An_api_that_cannot_be_reached_is_named_in_the_summary()
    {
        _api.ChangePasswordAsync(Arg.Any<ChangePassword>(), Arg.Any<CancellationToken>())
            .Returns<SessionDto>(_ => throw new HttpRequestException("down"));
        var cut = Render<ChangePasswordPage>();

        FillPasswords(cut, "123456", "abcdefg", "abcdefg");

        cut.WaitForAssertion(() => Summary(cut).ShouldBe(["The API could not be reached."]));
    }

    /// <summary>The one element of <paramref name="selector"/>; an assertion failure when there is none or more than one.</summary>
    private static AngleSharp.Dom.IElement One<T>(IRenderedComponent<T> cut, string selector)
        where T : IComponent =>
        cut.FindAll(selector).ShouldHaveSingleItem();

    /// <summary>A refusal that is no problem details names the API's answer, or says it answered with an error when that has no name.</summary>
    [Theory]
    [Trait("Item", "P-005")]
    [InlineData(500, "The API answered Internal Server Error.")]
    [InlineData(599, "The API answered with an error.")]
    public void A_refusal_without_problem_details_names_the_apis_answer(int status, string expected)
    {
        _api.ChangePasswordAsync(Arg.Any<ChangePassword>(), Arg.Any<CancellationToken>())
            .Returns<SessionDto>(_ => throw Answer((HttpStatusCode)status, "oops", "text/plain"));
        var cut = Render<ChangePasswordPage>();

        FillPasswords(cut, "123456", "abcdefg", "abcdefg");

        cut.WaitForAssertion(() => Summary(cut).ShouldBe([expected]));
    }

    /// <summary>The original's form is empty at every visit: what was typed on an earlier visit of the page is gone.</summary>
    [Fact]
    [Trait("Item", "P-005")]
    public void A_new_visit_of_the_change_password_page_starts_with_an_empty_form()
    {
        var first = Render<ChangePasswordPage>();
        One(first, "#OldPassword").Input("typed-before");
        One(first, "#NewPassword").Input("typed-before");
        One(first, "#ConfirmPassword").Input("typed-before");

        var cut = Render<ChangePasswordPage>();

        cut.FindAll("input[type=password]").Select(input => input.GetAttribute("value") ?? string.Empty).ShouldBe(["", "", ""]);
    }

    /// <summary>The manage page comes only once the layout learnt the new name, so it never shows the old one there.</summary>
    [Fact]
    [Trait("Item", "P-005")]
    public void A_saved_profile_goes_to_the_manage_page_only_once_the_new_name_is_known()
    {
        var answer = new TaskCompletionSource<IApiResponse<CurrentUserDto>>();
        _auth.GetCurrentUserAsync(Arg.Any<CancellationToken>()).Returns(answer.Task);
        var navigation = Services.GetRequiredService<NavigationManager>();
        var cut = Render<EditProfilePage>();
        cut.WaitForAssertion(() => One(cut, "#Email").GetAttribute("value").ShouldBe("pat@elsewhere.test"));

        FillProfile(cut, "pat@elsewhere.test", "New Name");

        navigation.Uri.ShouldBe("http://localhost/");
        answer.SetResult(FakeAuthApi.Response(HttpStatusCode.OK, new CurrentUserDto("pat", "New Name", [TicketDeskRoles.InternalUsers])));
        cut.WaitForAssertion(() => navigation.Uri.ShouldBe("http://localhost/account/manage?Message=ProfileSaveSuccess"));
    }

    private static string[] Summary<T>(IRenderedComponent<T> cut)
        where T : IComponent =>
        [.. cut.FindAll(".validation-summary-errors li").Select(item => item.TextContent)];

    private static void FillPasswords(IRenderedComponent<ChangePasswordPage> cut, string oldPassword, string newPassword, string confirmPassword)
    {
        One(cut, "#OldPassword").Input(oldPassword);
        One(cut, "#NewPassword").Input(newPassword);
        One(cut, "#ConfirmPassword").Input(confirmPassword);
        One(cut, "form").Submit();
    }

    private static void FillProfile(IRenderedComponent<EditProfilePage> cut, string email, string displayName)
    {
        One(cut, "#Email").Input(email);
        One(cut, "#DisplayName").Input(displayName);
        One(cut, "form").Submit();
    }

    /// <summary>A 400 of the API with problem details, as the Refit client throws it.</summary>
    private static ApiException Problem(string json) => Answer(HttpStatusCode.BadRequest, json, "application/problem+json");

    /// <summary>An answer of the API that is no success, as the Refit client throws it.</summary>
    private static ApiException Answer(HttpStatusCode status, string content, string mediaType)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://localhost:7028/api/account");
        using var response = new HttpResponseMessage(status)
        {
            RequestMessage = request,
            Content = new StringContent(content, Encoding.UTF8, mediaType),
        };
        return ApiException.Create(request, HttpMethod.Post, response, RefitSettings.ForJsonContext(ApiJsonContext.Default)).GetAwaiter().GetResult();
    }
}

/// <summary>
/// P-005: the account API's client on the client's real registrations with its real Refit client, only the network faked: the routes
/// and the JSON both ways, the refusal's field messages read from the problem details.
/// </summary>
public sealed class TicketDeskAccountClientTests : BunitContext
{
    private readonly AccountNetwork _network = new();

    public TicketDeskAccountClientTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        Services.ConfigureAll<HttpClientFactoryOptions>(options => options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = _network));
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    [Trait("Item", "P-005")]
    public async Task The_account_calls_take_their_routes_and_read_the_answers()
    {
        var account = Services.GetRequiredService<IAccountServiceDelegate>();

        (await account.GetProfileAsync(CancellationToken.None)).Value.ShouldBe(new ProfileDto("pat", "pat@elsewhere.test", "Pat Doe"));
        (await account.ChangePasswordAsync(new ChangePassword { OldPassword = "old", NewPassword = "abcdefg", ConfirmPassword = "abcdefg" }, CancellationToken.None))
            .Value!.Token.ShouldBe("the-token");
        (await account.EditProfileAsync(new EditProfile { Email = "pat@elsewhere.test", DisplayName = "Pat" }, CancellationToken.None))
            .Errors.ShouldBe(["The Username field is required."]);

        _network.Requests.ShouldBe([
            ("GET https://localhost:7028/api/account/profile", null),
            ("POST https://localhost:7028/api/account/change-password", """{"oldPassword":"old","newPassword":"abcdefg","confirmPassword":"abcdefg"}"""),
            ("POST https://localhost:7028/api/account/edit-profile", """{"userName":null,"email":"pat@elsewhere.test","displayName":"Pat"}"""),
        ]);
    }

    /// <summary>The network: it answers each route of the account API as the API does, and keeps what was asked.</summary>
    private sealed class AccountNetwork : HttpMessageHandler
    {
        public List<(string Line, string? Body)> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add(($"{request.Method} {request.RequestUri}", body));
            return request.RequestUri!.AbsolutePath switch
            {
                "/api/account/profile" => Json(request, HttpStatusCode.OK, """{"userName":"pat","email":"pat@elsewhere.test","displayName":"Pat Doe"}""", "application/json"),
                "/api/account/change-password" => Json(request, HttpStatusCode.OK, """{"token":"the-token","expires":"2026-12-24T00:00:00+00:00","persistent":false}""", "application/json"),
                _ => Json(request, HttpStatusCode.BadRequest, """{"title":"One or more validation errors occurred.","status":400,"errors":{"UserName":["The Username field is required."]}}""", "application/problem+json"),
            };
        }

        private static HttpResponseMessage Json(HttpRequestMessage request, HttpStatusCode status, string json, string mediaType) =>
            new(status) { RequestMessage = request, Content = new StringContent(json, Encoding.UTF8, mediaType) };
    }
}
