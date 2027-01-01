using System.Net;
using Bunit;
using Deskizr.Contracts.Users;
using Deskizr.Host.TicketDesk.Client;
using Deskizr.Host.TicketDesk.Client.Layout;
using Deskizr.Host.TicketDesk.Client.Users.Pages;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;

namespace Deskizr.Test.Integration.Users;

/// <summary>
/// P-004: the sign-in page and the signed-in layout rendered with bUnit on the client's real registrations (BR-13), only the sign-in
/// API and the browser faked: the in-process twins of the parity tests, for the mutation check (roadmap Q-6).
/// </summary>
public sealed class TicketDeskSignInPageTests : DesignSystemContext
{
    private const string UserName = "[data-dv=user-menu] [data-dv-part=trigger] > :not([aria-hidden])";
    private const string UserMenuEntries = "[data-testid=menu-wrapper] [tabindex]";
    private const string SettingsToggle = "[data-dv-part=nav] li > button";
    private const string VisitorLinks = "[data-dv-part=top-bar] a";
    private const string ProjectToggle = "#projectMenu button";
    private const string Title = "[data-dv=page-header] h1";
    private const string FieldErrors = "[id$=-error]";
    private const string AccessDenied = "[data-dv-part=main] [data-dv=empty-state]";

    private static readonly RenderFragment s_secretPage = builder =>
    {
        builder.OpenElement(0, "div");
        builder.AddAttribute(1, "id", "secret-page");
        builder.CloseElement();
    };

    private readonly IAuthApi _api;

    public TicketDeskSignInPageTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/", ["ticketdesk:HomeEnabled"] = "true" })
            .Build();
        Services.AddClient(configuration);
        _api = Services.AddFakeAuthApi();
        AddFakeSetupApi(ReadyDatabase);
        AddFakeProjectMenuApi();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    [Trait("Item", "P-004")]
    [Trait("AC", "AC-8")]
    public void The_form_names_each_required_field_and_sends_nothing()
    {
        var cut = Render<SignInPage>();

        cut.Find("form").Submit();

        cut.WaitForAssertion(() => cut.FindAll(FieldErrors).Select(message => message.TextContent)
            .ShouldBe(["The Username / Email field is required.", "The Password field is required."]));
        _api.DidNotReceive().SignInAsync(Arg.Any<SignIn>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [Trait("Item", "P-004")]
    [Trait("AC", "AC-8")]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public void The_demo_users_show_in_demo_mode(bool demoMode, int alerts)
    {
        _api.GetSignInOptionsAsync(Arg.Any<CancellationToken>()).Returns(new SignInOptionsDto(demoMode, RegisterEnabled: false));

        var cut = Render<SignInPage>();

        cut.FindAll("[data-demo-users]").Count.ShouldBe(alerts);
        cut.Find(Title).TextContent.ShouldBe("Sign In");
        cut.Find("[data-dv=form-section] > [data-dv-part=title]").TextContent.ShouldBe("Enter your Sign In Credentials");
        cut.FindAll("label").Select(label => label.TextContent.Trim()).ShouldBe(["Username / Email", "Password", "Remember me?"]);
    }

    [Fact]
    [Trait("Item", "P-004")]
    [Trait("AC", "AC-8")]
    public void A_wrong_password_shows_the_invalid_login_attempt_and_keeps_the_user_name()
    {
        _api.SignInAsync(Arg.Any<SignIn>(), Arg.Any<CancellationToken>()).Returns(FakeAuthApi.Response<SessionDto>(HttpStatusCode.BadRequest, null));
        var cut = Render<SignInPage>();

        Submit(cut, "pat", "wrong");

        cut.WaitForAssertion(() => cut.Find("[data-refusal]").TextContent.ShouldBe("Invalid login attempt."));
        cut.Find("#UserNameOrEmail").GetAttribute("value").ShouldBe("pat");
        cut.Find("#Password").GetAttribute("value").ShouldBeNullOrEmpty();
        cut.FindAll(FieldErrors).ShouldBeEmpty();
    }

    [Fact]
    [Trait("Item", "P-004")]
    [Trait("AC", "AC-8")]
    public void A_locked_out_account_shows_the_lockout_view()
    {
        _api.SignInAsync(Arg.Any<SignIn>(), Arg.Any<CancellationToken>()).Returns(FakeAuthApi.Response<SessionDto>(HttpStatusCode.Forbidden, null));
        var cut = Render<SignInPage>();

        Submit(cut, "pat", "wrong");

        cut.WaitForAssertion(() => cut.Find("[data-lockout]").TextContent.ShouldBe("Your account has been locked out. Please wait a few minutes and try again."));
        cut.Find(Title).TextContent.ShouldBe("Sign In");
        cut.FindAll("form").ShouldBeEmpty();
    }

    [Fact]
    [Trait("Item", "P-004")]
    [Trait("AC", "AC-8")]
    public void A_sign_in_sends_the_form_and_goes_to_the_return_url()
    {
        _api.SignInAsync(Arg.Any<SignIn>(), Arg.Any<CancellationToken>())
            .Returns(FakeAuthApi.Response<SessionDto>(HttpStatusCode.OK, new SessionDto("token", DateTimeOffset.UtcNow.AddDays(14), true)));
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/user/sign-in?ReturnUrl=%2Fabout");
        var cut = Render<SignInPage>();

        Submit(cut, "pat", "secret", rememberMe: true);

        cut.WaitForAssertion(() => navigation.Uri.ShouldBe("http://localhost/about"));
        _api.Received(1).SignInAsync(new SignIn { UserNameOrEmail = "pat", Password = "secret", RememberMe = true }, Arg.Any<CancellationToken>());
    }

    /// <summary>BR-14: the address after sign-in. Every form it refuses leads home, every form it accepts stays on this site; the value is decoded once.</summary>
    [Theory]
    [Trait("AC", "AC-8")]
    [InlineData("%2F", "")]
    [InlineData("%2Fticket%2F5", "ticket/5")]
    [InlineData("~%2Fabout", "about")]
    [InlineData("", "")]
    [InlineData("https%3A%2F%2Fexample.org", "")]
    [InlineData("%2F%2Fexample.org", "")]
    [InlineData("%2F%5Cexample.org", "")]
    [InlineData("~%2F%2Fexample.org", "")]
    [InlineData("~%2F%5Cexample.org", "")]
    [InlineData("%2F%09%2Fexample.org", "")]
    [InlineData("%2Fabout%0A", "")]
    [InlineData("javascript%3Aalert(1)", "")]
    [InlineData("about", "")]
    public void A_sign_in_goes_only_to_an_address_of_this_site(string returnUrl, string expected)
    {
        _api.SignInAsync(Arg.Any<SignIn>(), Arg.Any<CancellationToken>())
            .Returns(FakeAuthApi.Response<SessionDto>(HttpStatusCode.OK, new SessionDto("token", DateTimeOffset.UtcNow.AddDays(14), true)));
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo($"/user/sign-in?ReturnUrl={returnUrl}");
        var cut = Render<SignInPage>();

        Submit(cut, "pat", "secret");

        cut.WaitForAssertion(() => navigation.Uri.ShouldBe($"http://localhost/{expected}"));
    }

    /// <summary>A field the user passes through without a change says nothing (BR-6), so the page does not move under a click on the button.</summary>
    [Fact]
    [Trait("AC", "AC-8")]
    public void A_field_left_without_a_change_shows_no_message()
    {
        var cut = Render<SignInPage>();

        cut.Find("#UserNameOrEmail").Blur();

        cut.FindAll(FieldErrors).ShouldBeEmpty();
    }

    [Fact]
    [Trait("Item", "P-004")]
    [Trait("AC", "AC-2")]
    public void The_signed_in_layout_names_the_user_and_gives_an_administrator_the_settings_menu()
    {
        _api.SignedIn(new CurrentUserDto("admin@example.com", "Admin User", [TicketDeskRoles.Administrators]));

        var cut = RenderLayout();

        cut.WaitForAssertion(() => cut.FindAll(UserName).Select(name => name.TextContent).ShouldBe(["Admin User"]));
        cut.Find(UserName).Click();
        cut.WaitForAssertion(() => Links(cut, UserMenuEntries).ShouldBe(["My Account /account/manage", "Log Off "]));
        cut.FindAll(SettingsToggle).Select(toggle => toggle.TextContent.Trim()).ShouldBe(["Settings"]);
    }

    [Fact]
    [Trait("Item", "P-004")]
    [Trait("AC", "AC-2")]
    public void Settings_opens_on_its_toggle_and_lists_its_six_entries()
    {
        _api.SignedIn(new CurrentUserDto("admin@example.com", "Admin User", [TicketDeskRoles.Administrators]));
        var cut = RenderLayout();
        cut.WaitForAssertion(() => cut.FindAll(SettingsToggle).Select(toggle => toggle.GetAttribute("aria-expanded")).ShouldBe(["false"]));

        cut.Find(SettingsToggle).Click();

        cut.Find(SettingsToggle).GetAttribute("aria-expanded").ShouldBe("true");
        Links(cut, "[data-dv-part=nav] li li a").ShouldBe([
            "Manage Users /admin/users", "Manage Projects /admin/projects", "Application Settings /admin/application-settings",
            "Push Notification Settings /admin/push-notification-settings", "Demo Data Management /admin/data-management/demo", "Search Management /admin/search-manager"]);
    }

    [Fact]
    [Trait("Item", "P-004")]
    public void An_anonymous_visitor_has_no_user_menu_and_a_protected_page_sends_them_to_sign_in()
    {
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/admin/users");

        var cut = RenderLayout();

        cut.WaitForAssertion(() => navigation.Uri.ShouldBe("http://localhost/user/sign-in?ReturnUrl=%2Fadmin%2Fusers"));
        cut.WaitForAssertion(() => Links(cut, VisitorLinks).ShouldBe(["Sign In /user/sign-in"]));
        cut.FindAll(UserName).ShouldBeEmpty();
    }

    [Fact]
    [Trait("Item", "P-004")]
    public void A_user_without_the_role_goes_to_access_denied_and_the_page_is_not_shown()
    {
        _api.SignedIn(new CurrentUserDto("user@example.com", "Regular User", [TicketDeskRoles.InternalUsers]));
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/admin/users");

        // The layout alone, without the frame: without the router its page would stay the same at the new address.
        var cut = Render<MainLayout>(parameters => parameters.Add(layout => layout.Body, s_secretPage));

        cut.WaitForAssertion(() => navigation.Uri.ShouldBe("http://localhost/access-denied"));
        cut.FindAll("#secret-page").ShouldBeEmpty();
    }

    /// <summary>Through the router: the access denied page stands in the frame with its two texts and the link home.</summary>
    [Fact]
    [Trait("AC", "AC-7")]
    public void A_user_without_the_role_is_told_so_and_led_home()
    {
        _api.SignedIn(new CurrentUserDto("user@example.com", "Regular User", [TicketDeskRoles.InternalUsers]));
        Services.GetRequiredService<NavigationManager>().NavigateTo("/admin/users");

        var cut = Render<App>();

        cut.WaitForAssertion(() => cut.FindAll("[data-dv-part=main] [data-dv=page-header] h1").Select(heading => heading.TextContent).ShouldBe(["Access Denied"]));
        cut.Find($"{AccessDenied} [data-dv-part=title]").TextContent.Trim().ShouldBe("Your user account does not have access to the requested resource.");
        Links(cut, $"{AccessDenied} a").ShouldBe(["Home /"]);
    }

    [Fact]
    [Trait("Item", "P-004")]
    [Trait("AC", "AC-2")]
    public void Log_off_signs_out_on_the_api_goes_home_and_shows_the_links_of_a_visitor()
    {
        _api.SignedIn(new CurrentUserDto("user@example.com", "Regular User", [TicketDeskRoles.InternalUsers]));
        AddFakeProjectMenuApi(new(1, "Default"), new(2, "NullSoft"));
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/about");
        var cut = RenderLayout();
        cut.WaitForAssertion(() => cut.FindAll(UserName).Select(name => name.TextContent).ShouldBe(["Regular User"]));
        cut.WaitForAssertion(() => cut.FindAll(ProjectToggle).Count.ShouldBe(1));
        cut.Find(UserName).Click();
        cut.WaitForAssertion(() => cut.FindAll(UserMenuEntries).Count.ShouldBe(2));

        cut.FindAll(UserMenuEntries).Single(entry => entry.TextContent.Trim() == "Log Off").Click();

        cut.WaitForAssertion(() => Links(cut, VisitorLinks).ShouldBe(["Sign In /user/sign-in"]));
        navigation.Uri.ShouldBe("http://localhost/");
        cut.FindAll(UserName).ShouldBeEmpty();
        _api.Received(1).SignOutAsync(Arg.Any<CancellationToken>());
        cut.FindAll(ProjectToggle).ShouldBeEmpty();
    }

    private IRenderedComponent<AppFrame> RenderLayout() => RenderInLayout(s_secretPage);

    private static void Submit(IRenderedComponent<SignInPage> cut, string userName, string password, bool rememberMe = false)
    {
        cut.Find("#UserNameOrEmail").Change(userName);
        cut.Find("#Password").Change(password);
        cut.Find("#RememberMe").Change(rememberMe);
        cut.Find("form").Submit();
    }
}
