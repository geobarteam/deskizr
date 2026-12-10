using Deskizr.Contracts.Users;
using Deskizr.Host.TicketDesk.Client.Shared;
using Deskizr.Host.TicketDesk.Client.Shared.Services;
using Deskizr.Host.TicketDesk.Client.Users;
using NSubstitute;
using Shouldly;

namespace Deskizr.Test.Unit.Users;

/// <summary>P-004: the sign-in page's view model, its layout's sign-in state and page guard, and who is signed in, on fakes at the API's edge.</summary>
public sealed class SignInViewModelTests
{
    private static readonly SessionDto Session = new("token", new DateTimeOffset(2026, 3, 15, 9, 0, 0, TimeSpan.Zero), false);
    private static readonly CurrentUserDto Admin = new("admin@example.com", "Admin User", [TicketDeskRoles.Administrators]);
    private readonly IAuthServiceDelegate auth = Substitute.For<IAuthServiceDelegate>();
    private readonly ISessionTokenStore tokens = Substitute.For<ISessionTokenStore>();
    private readonly FakeNavigationManager navigation = new();

    [Theory]
    [Trait("Item", "P-004")]
    [InlineData("/about?x=1", "/about?x=1")]
    [InlineData("~/about", "/about")]
    [InlineData("https://example.com/", "/")]
    [InlineData(null, "/")]
    public async Task A_sign_in_keeps_the_session_learns_the_user_and_goes_to_the_local_return_url_or_home(string? returnUrl, string expected)
    {
        auth.SignInAsync(Arg.Any<SignIn>(), Arg.Any<CancellationToken>()).Returns((SignInOutcome.SignedIn, Session));
        auth.GetCurrentUserAsync(Arg.Any<CancellationToken>()).Returns(Admin);
        var currentUser = new CurrentUserService(auth, tokens);
        var viewModel = ViewModel(currentUser);

        await viewModel.SubmitAsync(returnUrl, CancellationToken.None);

        await tokens.Received(1).SaveAsync(Session);
        currentUser.User.ShouldBe(Admin);
        navigation.Navigated.ShouldBe([(expected, false)]);
        viewModel.Error.ShouldBeNull();
    }

    [Theory]
    [Trait("Item", "P-004")]
    [InlineData(SignInOutcome.Invalid, false, "Invalid login attempt.")]
    [InlineData(SignInOutcome.LockedOut, true, "Invalid login attempt.")]
    [InlineData(SignInOutcome.Failed, false, ServiceCalls.Unreachable)]
    public async Task A_failed_sign_in_stays_with_its_message_the_user_name_kept_and_the_password_emptied(SignInOutcome outcome, bool lockedOut, string error)
    {
        auth.SignInAsync(Arg.Any<SignIn>(), Arg.Any<CancellationToken>()).Returns((outcome, (SessionDto?)null));
        var viewModel = ViewModel(new CurrentUserService(auth, tokens));
        viewModel.Model.UserNameOrEmail = "pat";
        viewModel.Model.Password = "wrong";

        await viewModel.SubmitAsync("/about", CancellationToken.None);

        viewModel.Error.ShouldBe(error);
        viewModel.LockedOut.ShouldBe(lockedOut);
        viewModel.Model.UserNameOrEmail.ShouldBe("pat");
        viewModel.Model.Password.ShouldBeNull();
        navigation.Navigated.ShouldBeEmpty();
    }

    [Theory]
    [Trait("Item", "P-004")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_new_visit_empties_the_form_and_asks_the_api_for_the_demo_mode(bool demoMode)
    {
        auth.SignInAsync(Arg.Any<SignIn>(), Arg.Any<CancellationToken>()).Returns((SignInOutcome.LockedOut, (SessionDto?)null));
        auth.IsDemoModeAsync(Arg.Any<CancellationToken>()).Returns(demoMode);
        var viewModel = ViewModel(new CurrentUserService(auth, tokens));
        viewModel.Model.UserNameOrEmail = "pat";
        viewModel.Model.RememberMe = true;
        await viewModel.SubmitAsync(null, CancellationToken.None);

        await viewModel.LoadAsync(CancellationToken.None);

        viewModel.DemoMode.ShouldBe(demoMode);
        viewModel.Model.ShouldBe(new SignIn());
        viewModel.Error.ShouldBeNull();
        viewModel.LockedOut.ShouldBeFalse();
    }

    [Theory]
    [Trait("Item", "P-004")]
    [InlineData(true)]
    [InlineData(false)]
    public void The_register_link_follows_the_setting(bool registerEnabled) =>
        new SignInViewModel(auth, Substitute.For<ICurrentUserService>(), new TicketDeskSettings(true, registerEnabled), navigation)
            .RegisterEnabled.ShouldBe(registerEnabled);

    [Fact]
    [Trait("Item", "P-004")]
    public async Task The_api_is_asked_who_is_signed_in_once()
    {
        auth.GetCurrentUserAsync(Arg.Any<CancellationToken>()).Returns(Admin);
        var currentUser = new CurrentUserService(auth, tokens);
        var changes = 0;
        currentUser.Changed += () => changes++;

        await currentUser.EnsureLoadedAsync(CancellationToken.None);
        await currentUser.EnsureLoadedAsync(CancellationToken.None);

        currentUser.User.ShouldBe(Admin);
        changes.ShouldBe(1);
        await auth.Received(1).GetCurrentUserAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    [Trait("Item", "P-004")]
    public async Task A_sign_in_ends_only_once_the_api_said_who_is_signed_in()
    {
        var answer = new TaskCompletionSource<CurrentUserDto?>();
        auth.GetCurrentUserAsync(Arg.Any<CancellationToken>()).Returns(answer.Task);
        var currentUser = new CurrentUserService(auth, tokens);

        var signedIn = currentUser.SignedInAsync(Session, CancellationToken.None);
        signedIn.IsCompleted.ShouldBeFalse();
        answer.SetResult(Admin);
        await signedIn;

        currentUser.User.ShouldBe(Admin);
    }

    [Theory]
    [Trait("Item", "P-004")]
    [InlineData("admin/users", null, "/user/sign-in?ReturnUrl=%2Fadmin%2Fusers")]
    [InlineData("admin/users", TicketDeskRoles.HelpDeskUsers, "/access-denied")]
    [InlineData("admin/users", TicketDeskRoles.Administrators, null)]
    [InlineData("about", null, null)]
    public async Task The_layout_sends_a_visitor_the_page_does_not_allow_to_sign_in_or_access_denied(string path, string? role, string? expected)
    {
        auth.GetCurrentUserAsync(Arg.Any<CancellationToken>()).Returns(role is null ? null : new CurrentUserDto("pat", "Pat", [role]));
        var layout = Layout(new CurrentUserService(auth, tokens));

        (await layout.AuthorizeAsync(path, CancellationToken.None)).ShouldBe(expected);
    }

    [Theory]
    [Trait("Item", "P-004")]
    [InlineData(TicketDeskRoles.Administrators, true)]
    [InlineData(TicketDeskRoles.HelpDeskUsers, false)]
    public async Task Only_an_administrator_has_the_settings_menu_in_the_bar(string role, bool administrator)
    {
        auth.GetCurrentUserAsync(Arg.Any<CancellationToken>()).Returns(new CurrentUserDto("pat", "Pat", [TicketDeskRoles.InternalUsers, role]));
        var layout = Layout(new CurrentUserService(auth, tokens));

        await layout.AuthorizeAsync("", CancellationToken.None);

        layout.IsAdministrator.ShouldBe(administrator);
        layout.User!.DisplayName.ShouldBe("Pat");
    }

    [Fact]
    [Trait("Item", "P-004")]
    public async Task An_anonymous_visitor_is_no_administrator()
    {
        var layout = Layout(new CurrentUserService(auth, tokens));

        await layout.AuthorizeAsync("", CancellationToken.None);

        layout.IsAdministrator.ShouldBeFalse();
        layout.User.ShouldBeNull();
    }

    [Fact]
    [Trait("Item", "P-004")]
    public async Task Log_off_signs_out_on_the_api_forgets_the_session_closes_the_menus_and_goes_home()
    {
        auth.GetCurrentUserAsync(Arg.Any<CancellationToken>()).Returns(Admin);
        var currentUser = new CurrentUserService(auth, tokens);
        var layout = Layout(currentUser);
        await layout.AuthorizeAsync("", CancellationToken.None);
        var changes = 0;
        layout.UserChanged += () => changes++;
        layout.Toggle(LayoutViewModel.AccountMenu);

        await layout.SignOutAsync(CancellationToken.None);

        await auth.Received(1).SignOutAsync(Arg.Any<CancellationToken>());
        await tokens.Received(1).ClearAsync();
        layout.User.ShouldBeNull();
        layout.IsOpen(LayoutViewModel.AccountMenu).ShouldBeFalse();
        changes.ShouldBe(1);
        navigation.Navigated.ShouldBe([("/", false)]);
    }

    private SignInViewModel ViewModel(ICurrentUserService currentUser) =>
        new(auth, currentUser, new TicketDeskSettings(HomeEnabled: true, RegisterEnabled: false), navigation);

    private LayoutViewModel Layout(ICurrentUserService currentUser) =>
        new(new TicketDeskSettings(HomeEnabled: true, RegisterEnabled: false), TimeProvider.System, currentUser, navigation);
}
