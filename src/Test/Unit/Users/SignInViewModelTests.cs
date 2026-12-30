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
    /// <summary>The project menu's name, the layout's own; it stands beside the language menu until slice 3 of the spec DesignSystem.</summary>
    private const string ProjectMenu = "project";

    private static readonly SessionDto s_session = new("token", new DateTimeOffset(2026, 3, 15, 9, 0, 0, TimeSpan.Zero), false);
    private static readonly CurrentUserDto s_admin = new("admin@example.com", "Admin User", [TicketDeskRoles.Administrators]);
    private readonly IAuthServiceDelegate _auth = Substitute.For<IAuthServiceDelegate>();
    private readonly ISessionTokenStore _tokens = Substitute.For<ISessionTokenStore>();
    private readonly FakeNavigationManager _navigation = new();

    [Theory]
    [Trait("Item", "P-004")]
    [InlineData("/about?x=1", "/about?x=1")]
    [InlineData("~/about", "/about")]
    [InlineData("https://example.com/", "/")]
    [InlineData(null, "/")]
    public async Task A_sign_in_keeps_the_session_learns_the_user_and_goes_to_the_local_return_url_or_home(string? returnUrl, string expected)
    {
        _auth.SignInAsync(Arg.Any<SignIn>(), Arg.Any<CancellationToken>()).Returns((SignInOutcome.SignedIn, s_session));
        _auth.GetCurrentUserAsync(Arg.Any<CancellationToken>()).Returns(s_admin);
        var currentUser = new CurrentUserService(_auth, _tokens);
        var viewModel = ViewModel(currentUser);

        await viewModel.SubmitAsync(returnUrl, CancellationToken.None);

        await _tokens.Received(1).SaveAsync(s_session);
        currentUser.User.ShouldBe(s_admin);
        _navigation.Navigated.ShouldBe([(expected, false)]);
        viewModel.Error.ShouldBeNull();
    }

    [Theory]
    [Trait("Item", "P-004")]
    [InlineData(SignInOutcome.Invalid, false, "Invalid login attempt.")]
    [InlineData(SignInOutcome.LockedOut, true, "Invalid login attempt.")]
    [InlineData(SignInOutcome.Failed, false, ServiceCalls.Unreachable)]
    public async Task A_failed_sign_in_stays_with_its_message_the_user_name_kept_and_the_password_emptied(SignInOutcome outcome, bool lockedOut, string error)
    {
        _auth.SignInAsync(Arg.Any<SignIn>(), Arg.Any<CancellationToken>()).Returns((outcome, (SessionDto?)null));
        var viewModel = ViewModel(new CurrentUserService(_auth, _tokens));
        viewModel.Model.UserNameOrEmail = "pat";
        viewModel.Model.Password = "wrong";

        await viewModel.SubmitAsync("/about", CancellationToken.None);

        viewModel.Error.ShouldBe(error);
        viewModel.LockedOut.ShouldBe(lockedOut);
        viewModel.Model.UserNameOrEmail.ShouldBe("pat");
        viewModel.Model.Password.ShouldBeNull();
        _navigation.Navigated.ShouldBeEmpty();
    }

    [Theory]
    [Trait("Item", "P-004")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_new_visit_empties_the_form_and_asks_the_api_for_the_demo_mode(bool demoMode)
    {
        _auth.SignInAsync(Arg.Any<SignIn>(), Arg.Any<CancellationToken>()).Returns((SignInOutcome.LockedOut, (SessionDto?)null));
        _auth.IsDemoModeAsync(Arg.Any<CancellationToken>()).Returns(demoMode);
        var viewModel = ViewModel(new CurrentUserService(_auth, _tokens));
        viewModel.Model.UserNameOrEmail = "pat";
        viewModel.Model.RememberMe = true;
        await viewModel.SubmitAsync(null, CancellationToken.None);

        await viewModel.LoadAsync(CancellationToken.None);

        viewModel.DemoMode.ShouldBe(demoMode);
        viewModel.Model.ShouldBe(new SignIn());
        viewModel.Error.ShouldBeNull();
        viewModel.LockedOut.ShouldBeFalse();
    }

    [Fact]
    [Trait("Item", "P-004")]
    public async Task The_api_is_asked_who_is_signed_in_once()
    {
        _auth.GetCurrentUserAsync(Arg.Any<CancellationToken>()).Returns(s_admin);
        var currentUser = new CurrentUserService(_auth, _tokens);
        var changes = 0;
        currentUser.Changed += () => changes++;

        await currentUser.EnsureLoadedAsync(CancellationToken.None);
        await currentUser.EnsureLoadedAsync(CancellationToken.None);

        currentUser.User.ShouldBe(s_admin);
        changes.ShouldBe(1);
        await _auth.Received(1).GetCurrentUserAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    [Trait("Item", "P-004")]
    public async Task A_sign_in_ends_only_once_the_api_said_who_is_signed_in()
    {
        var answer = new TaskCompletionSource<CurrentUserDto?>();
        _auth.GetCurrentUserAsync(Arg.Any<CancellationToken>()).Returns(answer.Task);
        var currentUser = new CurrentUserService(_auth, _tokens);

        var signedIn = currentUser.SignedInAsync(s_session, CancellationToken.None);
        signedIn.IsCompleted.ShouldBeFalse();
        answer.SetResult(s_admin);
        await signedIn;

        currentUser.User.ShouldBe(s_admin);
    }

    [Theory]
    [Trait("Item", "P-004")]
    [InlineData("admin/users", null, "/user/sign-in?ReturnUrl=%2Fadmin%2Fusers")]
    [InlineData("admin/users", TicketDeskRoles.HelpDeskUsers, "/access-denied")]
    [InlineData("admin/users", TicketDeskRoles.Administrators, null)]
    [InlineData("about", null, null)]
    public async Task The_layout_sends_a_visitor_the_page_does_not_allow_to_sign_in_or_access_denied(string path, string? role, string? expected)
    {
        _auth.GetCurrentUserAsync(Arg.Any<CancellationToken>()).Returns(role is null ? null : new CurrentUserDto("pat", "Pat", [role]));
        var layout = Layout(new CurrentUserService(_auth, _tokens));

        (await layout.AuthorizeAsync(path, CancellationToken.None)).ShouldBe(expected);
    }

    [Theory]
    [Trait("Item", "P-004")]
    [InlineData(TicketDeskRoles.Administrators, true)]
    [InlineData(TicketDeskRoles.HelpDeskUsers, false)]
    public async Task Only_an_administrator_has_the_settings_menu_in_the_bar(string role, bool administrator)
    {
        _auth.GetCurrentUserAsync(Arg.Any<CancellationToken>()).Returns(new CurrentUserDto("pat", "Pat", [TicketDeskRoles.InternalUsers, role]));
        var layout = Layout(new CurrentUserService(_auth, _tokens));

        await layout.AuthorizeAsync("", CancellationToken.None);

        layout.IsAdministrator.ShouldBe(administrator);
        layout.User!.DisplayName.ShouldBe("Pat");
    }

    [Fact]
    [Trait("Item", "P-004")]
    public async Task An_anonymous_visitor_is_no_administrator()
    {
        var layout = Layout(new CurrentUserService(_auth, _tokens));

        await layout.AuthorizeAsync("", CancellationToken.None);

        layout.IsAdministrator.ShouldBeFalse();
        layout.User.ShouldBeNull();
    }

    [Fact]
    [Trait("Item", "P-004")]
    public async Task Log_off_signs_out_on_the_api_forgets_the_session_closes_the_menus_and_goes_home()
    {
        _auth.GetCurrentUserAsync(Arg.Any<CancellationToken>()).Returns(s_admin);
        var currentUser = new CurrentUserService(_auth, _tokens);
        var layout = Layout(currentUser);
        await layout.AuthorizeAsync("", CancellationToken.None);
        var changes = 0;
        layout.UserChanged += () => changes++;
        layout.Toggle(ProjectMenu);

        await layout.SignOutAsync(CancellationToken.None);

        await _auth.Received(1).SignOutAsync(Arg.Any<CancellationToken>());
        await _tokens.Received(1).ClearAsync();
        layout.User.ShouldBeNull();
        layout.IsOpen(ProjectMenu).ShouldBeFalse();
        changes.ShouldBe(1);
        _navigation.Navigated.ShouldBe([("/", false)]);
    }

    private SignInViewModel ViewModel(ICurrentUserService currentUser) =>
        new(_auth, currentUser, _navigation);

    private LayoutViewModel Layout(ICurrentUserService currentUser) =>
        new(new TicketDeskSettings(HomeEnabled: true), TimeProvider.System, currentUser, _auth, _navigation);
}
