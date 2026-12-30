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
public sealed class TicketDeskSignInPageTests : BunitContext
{
    private readonly IAuthApi _api;

    public TicketDeskSignInPageTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/", ["ticketdesk:HomeEnabled"] = "true" })
            .Build();
        Services.AddClient(configuration);
        _api = Services.AddFakeAuthApi();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    [Trait("Item", "P-004")]
    public void The_form_names_each_required_field_and_sends_nothing()
    {
        var cut = Render<SignInPage>();

        cut.Find("form").Submit();

        cut.WaitForAssertion(() => cut.FindAll(".validation-message").Select(message => message.TextContent)
            .ShouldBe(["The Username / Email field is required.", "The Password field is required."]));
        _api.DidNotReceive().SignInAsync(Arg.Any<SignIn>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [Trait("Item", "P-004")]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public void The_demo_users_show_in_demo_mode(bool demoMode, int alerts)
    {
        _api.GetSignInOptionsAsync(Arg.Any<CancellationToken>()).Returns(new SignInOptionsDto(demoMode, RegisterEnabled: false));

        var cut = Render<SignInPage>();

        cut.FindAll(".alert-warning").Count.ShouldBe(alerts);
        cut.Find("legend").TextContent.ShouldBe("Sign In");
        cut.Find(".panel-title").TextContent.ShouldBe("Enter your Sign In Credentials");
        cut.FindAll("label").Select(label => label.TextContent.Trim()).ShouldBe(["Username / Email", "Password", "Remember me?"]);
    }

    [Fact]
    [Trait("Item", "P-004")]
    public void A_wrong_password_shows_the_invalid_login_attempt_and_keeps_the_user_name()
    {
        _api.SignInAsync(Arg.Any<SignIn>(), Arg.Any<CancellationToken>()).Returns(FakeAuthApi.Response<SessionDto>(HttpStatusCode.BadRequest, null));
        var cut = Render<SignInPage>();

        Submit(cut, "pat", "wrong");

        cut.WaitForAssertion(() => cut.Find(".validation-summary-errors li").TextContent.ShouldBe("Invalid login attempt."));
        cut.Find("#UserNameOrEmail").GetAttribute("value").ShouldBe("pat");
        cut.Find("#Password").GetAttribute("value").ShouldBeNullOrEmpty();
    }

    [Fact]
    [Trait("Item", "P-004")]
    public void A_locked_out_account_shows_the_lockout_view()
    {
        _api.SignInAsync(Arg.Any<SignIn>(), Arg.Any<CancellationToken>()).Returns(FakeAuthApi.Response<SessionDto>(HttpStatusCode.Forbidden, null));
        var cut = Render<SignInPage>();

        Submit(cut, "pat", "wrong");

        cut.WaitForAssertion(() => cut.Find(".alert-danger").TextContent.ShouldBe("Your account has been locked out. Please wait a few minutes and try again."));
        cut.Find("legend").TextContent.ShouldBe("Sign In");
        cut.FindAll("form").ShouldBeEmpty();
    }

    [Fact]
    [Trait("Item", "P-004")]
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

    [Fact]
    [Trait("Item", "P-004")]
    public void The_signed_in_layout_names_the_user_and_gives_an_administrator_the_settings_menu()
    {
        _api.SignedIn(new CurrentUserDto("admin@example.com", "Admin User", [TicketDeskRoles.Administrators]));

        var cut = RenderLayout();

        cut.WaitForAssertion(() => cut.Find("#main-menu-collapse li.dropdown:has(.fa-user) > a").TextContent.Trim().ShouldBe("Admin User"));
        cut.FindAll("#main-menu-collapse li.dropdown:has(.fa-user) .dropdown-menu a").Select(link => link.TextContent).ShouldBe(["My Account", "Log Off"]);
        cut.FindAll("#mainNav > .container-fluid .dropdown-menu-right a").Select(link => link.GetAttribute("href")).ShouldBe([
            "/admin/users", "/admin/projects", "/admin/application-settings", "/admin/push-notification-settings", "/admin/data-management/demo", "/admin/search-manager"]);
    }

    [Fact]
    [Trait("Item", "P-004")]
    public void The_settings_menu_of_the_bar_opens_on_its_toggle()
    {
        _api.SignedIn(new CurrentUserDto("admin@example.com", "Admin User", [TicketDeskRoles.Administrators]));
        var cut = RenderLayout();
        cut.WaitForAssertion(() => cut.Find("#mainNav > .container-fluid button.dropdown-toggle"));

        cut.Find("#mainNav > .container-fluid button.dropdown-toggle").Click();

        cut.Find("#mainNav > .container-fluid span.dropdown").ClassList.ShouldContain("open");
    }

    [Fact]
    [Trait("Item", "P-004")]
    public void An_anonymous_visitor_has_no_bar_under_the_menu_and_a_protected_page_sends_them_to_sign_in()
    {
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/admin/users");

        var cut = RenderLayout();

        cut.WaitForAssertion(() => navigation.Uri.ShouldBe("http://localhost/user/sign-in?ReturnUrl=%2Fadmin%2Fusers"));
        cut.FindAll("#mainNav > .container-fluid").ShouldBeEmpty();
        cut.Find("#main-menu-collapse li.dropdown:has(.fa-user) > a").TextContent.Trim().ShouldBe("Account");
    }

    [Fact]
    [Trait("Item", "P-004")]
    public void A_user_without_the_role_goes_to_access_denied_and_the_page_is_not_shown()
    {
        _api.SignedIn(new CurrentUserDto("user@example.com", "Regular User", [TicketDeskRoles.InternalUsers]));
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/admin/users");

        var cut = RenderLayout();

        cut.WaitForAssertion(() => navigation.Uri.ShouldBe("http://localhost/access-denied"));
        cut.FindAll("#secret-page").ShouldBeEmpty();
    }

    [Fact]
    [Trait("Item", "P-004")]
    public void Log_off_signs_out_on_the_api_and_shows_the_anonymous_menu()
    {
        _api.SignedIn(new CurrentUserDto("user@example.com", "Regular User", [TicketDeskRoles.InternalUsers]));
        var cut = RenderLayout();
        cut.WaitForAssertion(() => cut.Find("#main-menu-collapse li.dropdown:has(.fa-user) > a").TextContent.Trim().ShouldBe("Regular User"));

        cut.FindAll("#main-menu-collapse li.dropdown:has(.fa-user) .dropdown-menu a").Single(link => link.TextContent == "Log Off").Click();

        cut.WaitForAssertion(() => cut.Find("#main-menu-collapse li.dropdown:has(.fa-user) > a").TextContent.Trim().ShouldBe("Account"));
        _api.Received(1).SignOutAsync(Arg.Any<CancellationToken>());
        cut.FindAll("#mainNav > .container-fluid").ShouldBeEmpty();
    }

    private IRenderedComponent<MainLayout> RenderLayout() =>
        Render<MainLayout>(parameters => parameters.Add(layout => layout.Body, (RenderFragment)(builder =>
        {
            builder.OpenElement(0, "div");
            builder.AddAttribute(1, "id", "secret-page");
            builder.CloseElement();
        })));

    private static void Submit(IRenderedComponent<SignInPage> cut, string userName, string password, bool rememberMe = false)
    {
        cut.Find("#UserNameOrEmail").Change(userName);
        cut.Find("#Password").Change(password);
        cut.Find("#RememberMe").Change(rememberMe);
        cut.Find("form").Submit();
    }
}
