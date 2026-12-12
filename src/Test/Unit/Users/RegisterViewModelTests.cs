using Deskizr.Contracts.Users;
using Deskizr.Host.TicketDesk.Client.Shared;
using Deskizr.Host.TicketDesk.Client.Users;
using NSubstitute;
using Shouldly;

namespace Deskizr.Test.Unit.Users;

/// <summary>P-006: the register page's view model and the layout's register link, on fakes at the API's edge.</summary>
public sealed class RegisterViewModelTests
{
    private static readonly SessionDto Session = new("token", new DateTimeOffset(2026, 3, 15, 9, 0, 0, TimeSpan.Zero), false);
    private readonly IAuthServiceDelegate auth = Substitute.For<IAuthServiceDelegate>();
    private readonly ICurrentUserService currentUser = Substitute.For<ICurrentUserService>();
    private readonly FakeNavigationManager navigation = new();

    /// <summary>While registration is off the page goes home in its place, as the original's redirect does, leaving no visit behind it.</summary>
    [Fact]
    [Trait("Item", "P-006")]
    public async Task While_registration_is_off_the_page_is_replaced_by_home()
    {
        var viewModel = new RegisterViewModel(auth, currentUser, navigation);

        await viewModel.LoadAsync(CancellationToken.None);

        viewModel.Shown.ShouldBeFalse();
        navigation.Navigated.ShouldBe([("/", true)]);
    }

    [Fact]
    [Trait("Item", "P-006")]
    public async Task A_registration_keeps_the_session_and_goes_home()
    {
        auth.IsRegisterEnabledAsync(Arg.Any<CancellationToken>()).Returns(true);
        auth.RegisterAsync(Arg.Any<Register>(), Arg.Any<CancellationToken>()).Returns(new FormResult<SessionDto>(Session, []));
        var viewModel = new RegisterViewModel(auth, currentUser, navigation);
        await viewModel.LoadAsync(CancellationToken.None);

        await viewModel.SubmitAsync(CancellationToken.None);

        await currentUser.Received(1).SignedInAsync(Session, Arg.Any<CancellationToken>());
        navigation.Navigated.ShouldBe([("/", false)]);
    }

    /// <summary>The original's form is empty at every visit, without the messages of an earlier refusal.</summary>
    [Fact]
    [Trait("Item", "P-006")]
    public async Task A_new_visit_after_a_refusal_starts_with_an_empty_form_and_no_message()
    {
        auth.IsRegisterEnabledAsync(Arg.Any<CancellationToken>()).Returns(true);
        auth.RegisterAsync(Arg.Any<Register>(), Arg.Any<CancellationToken>()).Returns(new FormResult<SessionDto>(null, ["Name pat is already taken."]));
        var viewModel = new RegisterViewModel(auth, currentUser, navigation);
        await viewModel.LoadAsync(CancellationToken.None);
        viewModel.Model.UserName = "pat";
        viewModel.Model.Email = "pat@elsewhere.test";
        viewModel.Model.DisplayName = "Pat";
        await viewModel.SubmitAsync(CancellationToken.None);
        viewModel.Errors.ShouldBe(["Name pat is already taken."]);
        viewModel.Model.Password = "typed-again";
        viewModel.Model.ConfirmPassword = "typed-again";

        await viewModel.LoadAsync(CancellationToken.None);

        viewModel.Errors.ShouldBeEmpty();
        viewModel.Model.ShouldBe(new Register());
    }

    /// <summary>The layout asks the API once whether registration is on, not at every page.</summary>
    [Fact]
    [Trait("Item", "P-006")]
    public async Task The_layout_asks_the_api_once_whether_registration_is_on()
    {
        auth.IsRegisterEnabledAsync(Arg.Any<CancellationToken>()).Returns(true);
        var layout = new LayoutViewModel(new TicketDeskSettings(HomeEnabled: true), TimeProvider.System, currentUser, auth, navigation);

        await layout.AuthorizeAsync("about", CancellationToken.None);
        await layout.AuthorizeAsync("", CancellationToken.None);

        layout.RegisterEnabled.ShouldBeTrue();
        await auth.Received(1).IsRegisterEnabledAsync(Arg.Any<CancellationToken>());
    }
}
