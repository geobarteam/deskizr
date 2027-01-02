using System.Globalization;
using System.Net;
using System.Text;
using Bunit;
using Deskizr.Contracts.Users;
using Deskizr.Host.TicketDesk.Client;
using Deskizr.Host.TicketDesk.Client.Users.Pages;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Refit;
using Shouldly;

namespace Deskizr.Test.Integration.Users;

/// <summary>
/// P-006: the register page, and the links to it on the sign-in page and in the layout, rendered with bUnit on the client's real
/// registrations (BR-13), only the sign-in API and the browser faked: the in-process twins of the parity tests, for the mutation check.
/// Whether registration is on is the API's setting, as it is the original's server's.
/// </summary>
public sealed class TicketDeskRegisterPageTests : DesignSystemContext
{
    private const string FieldErrors = "[id$=-error]";
    private const string FormLinks = "[data-dv=form-actions] a";

    private readonly IAuthApi _api;

    public TicketDeskRegisterPageTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/", ["ticketdesk:HomeEnabled"] = "true" })
            .Build();
        Services.AddClient(configuration);
        _api = Services.AddFakeAuthApi();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    [Trait("Item", "P-006")]
    [Trait("AC", "AC-9")]
    public void With_registration_off_the_register_page_goes_home()
    {
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/user/register");

        var cut = Render<RegisterPage>();

        cut.WaitForAssertion(() => navigation.Uri.ShouldBe("http://localhost/"));
        cut.FindAll("form").ShouldBeEmpty();
    }

    [Fact]
    [Trait("Item", "P-006")]
    [Trait("AC", "AC-9")]
    public void The_register_page_shows_its_form()
    {
        RegistrationOn();

        var cut = Render<RegisterPage>();

        cut.WaitForAssertion(() => One(cut, "[data-dv=page-header] h1").TextContent.ShouldBe("Register for a new user account"));
        One(cut, "[data-dv=form-section] > [data-dv-part=title]").TextContent.ShouldBe("Account Details");
        cut.FindAll("form label").Select(label => label.TextContent.Trim()).ShouldBe(["Username", "Email", "Password", "Confirm password", "Display Name"]);
        cut.FindAll("input[type=password]").Select(input => input.Id).ShouldBe(["Password", "ConfirmPassword"]);
        One(cut, "button[type=submit]").TextContent.Trim().ShouldBe("Register");
        Links(cut, FormLinks).ShouldBe(["Login with an existing account /user/sign-in"]);
        Summary(cut).ShouldBeEmpty();
    }

    [Fact]
    [Trait("Item", "P-006")]
    [Trait("AC", "AC-9")]
    public void The_form_names_each_field_it_refuses_in_the_order_of_the_fields_and_sends_nothing()
    {
        RegistrationOn();
        var cut = Render<RegisterPage>();
        cut.WaitForAssertion(() => One(cut, "form"));

        Fill(cut, "rules", "not-an-address", "abc", "abd", string.Empty);

        cut.WaitForAssertion(() => Summary(cut).ShouldBe([
            "The Email field is not a valid e-mail address.", "The Password must be at least 6 characters long.",
            "The password and confirmation password do not match.", "The Display Name field is required."]));
        cut.FindAll(FieldErrors).Select(message => message.TextContent).ShouldBe(Summary(cut));
        _api.DidNotReceive().RegisterAsync(Arg.Any<Register>(), Arg.Any<CancellationToken>());
    }

    /// <summary>A field's message comes while the user types, under the field and in the summary, and not for a field left without a change (BR-6).</summary>
    [Fact]
    [Trait("AC", "AC-9")]
    public void A_message_comes_as_the_field_is_typed_and_not_when_it_is_only_left()
    {
        RegistrationOn();
        var cut = Render<RegisterPage>();
        cut.WaitForAssertion(() => One(cut, "form"));
        One(cut, "#UserName").Blur();

        One(cut, "#Email").Input("x");

        cut.WaitForAssertion(() => Summary(cut).ShouldBe(["The Email field is not a valid e-mail address."]));
        cut.FindAll(FieldErrors).Select(message => message.TextContent).ShouldBe(["The Email field is not a valid e-mail address."]);
    }

    /// <summary>BR-12: the summary's own title is Deskizr's text, since the design system has no German and no Portuguese.</summary>
    [Theory]
    [Trait("AC", "AC-6")]
    [InlineData("en-US", "Check the form")]
    [InlineData("de-DE", "Bitte prüfen Sie das Formular")]
    [InlineData("pt-BR", "Verifique o formulário")]
    public void The_summary_is_titled_in_the_chosen_language(string culture, string title)
    {
        RegistrationOn();
        var before = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            var cut = Render<RegisterPage>();
            cut.WaitForAssertion(() => One(cut, "form"));

            One(cut, "form").Submit();

            cut.WaitForAssertion(() => One(cut, "[data-dv=validation-summary] p").TextContent.ShouldBe(title));
        }
        finally
        {
            CultureInfo.CurrentUICulture = before;
        }
    }

    /// <summary>The API's refusal in the summary; the password fields emptied, the other fields kept (<c>UserController.cs:107-111</c>).</summary>
    [Fact]
    [Trait("Item", "P-006")]
    [Trait("AC", "AC-9")]
    public void A_refusal_shows_the_apis_messages_empties_the_passwords_and_keeps_the_rest()
    {
        RegistrationOn();
        _api.RegisterAsync(Arg.Any<Register>(), Arg.Any<CancellationToken>())
            .Returns<SessionDto>(_ => throw Problem("""{"title":"One or more validation errors occurred.","status":400,"errors":{"":["Name pat is already taken.","Email 'pat@elsewhere.test' is already taken."]}}"""));
        var cut = Render<RegisterPage>();
        cut.WaitForAssertion(() => One(cut, "form"));

        Fill(cut, "pat", "pat@elsewhere.test", "abcdef", "abcdef", "Pat Doe");

        cut.WaitForAssertion(() => Summary(cut).ShouldBe(["Name pat is already taken.", "Email 'pat@elsewhere.test' is already taken."]));
        One(cut, "#UserName").GetAttribute("value").ShouldBe("pat");
        One(cut, "#Email").GetAttribute("value").ShouldBe("pat@elsewhere.test");
        One(cut, "#DisplayName").GetAttribute("value").ShouldBe("Pat Doe");
        cut.FindAll("input[type=password]").Select(input => input.GetAttribute("value") ?? string.Empty).ShouldBe(["", ""]);
        cut.FindAll(FieldErrors).ShouldBeEmpty();
        _api.Received(1).RegisterAsync(
            new Register { UserName = "pat", Email = "pat@elsewhere.test", Password = "abcdef", ConfirmPassword = "abcdef", DisplayName = "Pat Doe" },
            Arg.Any<CancellationToken>());
    }

    /// <summary>A registration keeps the new session, learns who is signed in, and goes home (<c>UserController.cs:81-105</c>).</summary>
    [Fact]
    [Trait("Item", "P-006")]
    [Trait("AC", "AC-9")]
    public void A_registration_signs_the_new_user_in_and_goes_home()
    {
        RegistrationOn();
        _api.RegisterAsync(Arg.Any<Register>(), Arg.Any<CancellationToken>()).Returns(new SessionDto("token", DateTimeOffset.UtcNow.AddDays(14), Persistent: false));
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/user/register");
        var cut = Render<RegisterPage>();
        cut.WaitForAssertion(() => One(cut, "form"));
        _api.SignedIn(new CurrentUserDto("pat", "Pat Doe", [TicketDeskRoles.PendingUsers]));

        Fill(cut, "pat", "pat@elsewhere.test", "abcdef", "abcdef", "Pat Doe");

        cut.WaitForAssertion(() => navigation.Uri.ShouldBe("http://localhost/"));
        _api.Received().GetCurrentUserAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    [Trait("Item", "P-006")]
    [Trait("AC", "AC-9")]
    public void An_api_that_cannot_be_reached_is_named_in_the_summary()
    {
        RegistrationOn();
        _api.RegisterAsync(Arg.Any<Register>(), Arg.Any<CancellationToken>()).Returns<SessionDto>(_ => throw new HttpRequestException("down"));
        var cut = Render<RegisterPage>();
        cut.WaitForAssertion(() => One(cut, "form"));

        Fill(cut, "pat", "pat@elsewhere.test", "abcdef", "abcdef", "Pat Doe");

        cut.WaitForAssertion(() => Summary(cut).ShouldBe(["The API could not be reached."]));
    }

    [Theory]
    [Trait("Item", "P-006")]
    [Trait("AC", "AC-9")]
    [InlineData(true, new[] { "Register as a new user /user/register" })]
    [InlineData(false, new string[0])]
    public void The_sign_in_page_links_to_the_register_page_while_registration_is_on(bool on, string[] links)
    {
        _api.GetSignInOptionsAsync(Arg.Any<CancellationToken>()).Returns(new SignInOptionsDto(DemoMode: false, RegisterEnabled: on));

        var cut = Render<SignInPage>();

        cut.WaitForAssertion(() => Links(cut, FormLinks).ShouldBe(links));
    }

    [Theory]
    [Trait("Item", "P-006")]
    [Trait("AC", "AC-2")]
    [InlineData(true, new[] { "Register /user/register", "Sign In /user/sign-in" })]
    [InlineData(false, new[] { "Sign In /user/sign-in" })]
    public void The_top_bar_of_an_anonymous_visitor_links_to_the_register_page_while_registration_is_on(bool on, string[] expected)
    {
        _api.GetSignInOptionsAsync(Arg.Any<CancellationToken>()).Returns(new SignInOptionsDto(DemoMode: false, RegisterEnabled: on));
        AddFakeSetupApi(ReadyDatabase);

        var cut = RenderInLayout(_ => { });

        cut.WaitForAssertion(() => Links(cut, "[data-dv-part=top-bar] a").ShouldBe(expected));
    }

    private void RegistrationOn() =>
        _api.GetSignInOptionsAsync(Arg.Any<CancellationToken>()).Returns(new SignInOptionsDto(DemoMode: false, RegisterEnabled: true));

    /// <summary>The one element of <paramref name="selector"/>; an assertion failure when there is none or more than one.</summary>
    private static AngleSharp.Dom.IElement One<T>(IRenderedComponent<T> cut, string selector)
        where T : IComponent =>
        cut.FindAll(selector).ShouldHaveSingleItem();

    private static string[] Summary<T>(IRenderedComponent<T> cut)
        where T : IComponent =>
        [.. cut.FindAll("[data-dv=validation-summary] li, [data-refusal]").Select(item => item.TextContent)];

    private static void Fill(IRenderedComponent<RegisterPage> cut, string userName, string email, string password, string confirmPassword, string displayName)
    {
        One(cut, "#UserName").Input(userName);
        One(cut, "#Email").Input(email);
        One(cut, "#Password").Input(password);
        One(cut, "#ConfirmPassword").Input(confirmPassword);
        One(cut, "#DisplayName").Input(displayName);
        One(cut, "form").Submit();
    }

    /// <summary>A 400 of the API with problem details, as the Refit client throws it.</summary>
    private static ApiException Problem(string json)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://localhost:7028/api/auth/register");
        using var response = new HttpResponseMessage(HttpStatusCode.BadRequest)
        {
            RequestMessage = request,
            Content = new StringContent(json, Encoding.UTF8, "application/problem+json"),
        };
        return ApiException.Create(request, HttpMethod.Post, response, RefitSettings.ForJsonContext(ApiJsonContext.Default)).GetAwaiter().GetResult();
    }
}
