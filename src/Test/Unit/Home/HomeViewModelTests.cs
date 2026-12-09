using Deskizr.Contracts.Home;
using Deskizr.Host.TicketDesk.Client.Home;
using Deskizr.Host.TicketDesk.Client.Shared;
using Deskizr.Host.TicketDesk.Client.Shared.Services;
using Microsoft.AspNetCore.Components;
using NSubstitute;
using Shouldly;

namespace Deskizr.Test.Unit.Home;

/// <summary>
/// P-001: the original's home action shows the home page when HomeEnabled is on and otherwise answers a permanent redirect to the
/// ticket center (<c>TicketDesk.Web.Client/Controllers/HomeController.cs:42-52</c>). The reference run has HomeEnabled on, so the
/// redirect is proven here and not by a parity test (the note's Q-1).
/// </summary>
public sealed class HomeViewModelTests
{
    private readonly IHomeServiceDelegate home = Substitute.For<IHomeServiceDelegate>();
    private readonly RecordingNavigation navigation = new();

    [Fact]
    [Trait("Item", "P-001")]
    public async Task With_the_home_page_off_the_visitor_is_sent_to_the_ticket_center_in_place_of_the_home_page()
    {
        var model = new HomeViewModel(new TicketDeskSettings(HomeEnabled: false, RegisterEnabled: false), home, navigation);

        await model.LoadAsync(CancellationToken.None);

        model.ShowHome.ShouldBeFalse();
        navigation.Navigated.ShouldBe([("https://localhost/tickets", true)]);
        await home.DidNotReceiveWithAnyArgs().GetHostingAsync(default);
    }

    [Theory]
    [Trait("Item", "P-001")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task With_the_home_page_on_it_greets_an_Azure_host_only_when_the_API_runs_on_one(bool onAzure)
    {
        home.GetHostingAsync(Arg.Any<CancellationToken>()).Returns(ServiceResult.Ok(new HostingDto(onAzure)));
        var model = new HomeViewModel(new TicketDeskSettings(HomeEnabled: true, RegisterEnabled: false), home, navigation);

        await model.LoadAsync(CancellationToken.None);

        model.ShowHome.ShouldBeTrue();
        model.OnAzureAppService.ShouldBe(onAzure);
        model.Failed.ShouldBeFalse();
        navigation.Navigated.ShouldBeEmpty();
    }

    [Fact]
    [Trait("Item", "P-001")]
    [Trait("Deviation", "DEV-3")]
    public async Task When_the_API_fails_the_home_page_gives_way_to_the_error_page()
    {
        home.GetHostingAsync(Arg.Any<CancellationToken>()).Returns(ServiceResult.Failed<HostingDto>("An unexpected error occurred."));
        var model = new HomeViewModel(new TicketDeskSettings(HomeEnabled: true, RegisterEnabled: false), home, navigation);

        await model.LoadAsync(CancellationToken.None);

        model.Failed.ShouldBeTrue();
        model.OnAzureAppService.ShouldBeFalse();
    }

    /// <summary>A navigation manager that keeps where it was sent and whether the history entry was replaced.</summary>
    private sealed class RecordingNavigation : NavigationManager
    {
        public RecordingNavigation() => Initialize("https://localhost/", "https://localhost/");

        public List<(string Uri, bool Replace)> Navigated { get; } = [];

        protected override void NavigateToCore(string uri, NavigationOptions options) =>
            Navigated.Add((ToAbsoluteUri(uri).ToString(), options.ReplaceHistoryEntry));
    }
}
