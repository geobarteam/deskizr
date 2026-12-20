using Deskizr.Host.TicketDesk.Client.Shared.Services;
using Deskizr.Host.TicketDesk.Client.Tickets;
using Deskizr.Host.TicketDesk.Client.Users;
using NSubstitute;
using Shouldly;

namespace Deskizr.Test.Unit.Tickets;

/// <summary>P-025: the demo data page's view model; a failed action shows the error page, as the original's failing action does, and no outcome.</summary>
public sealed class DataManagementViewModelTests
{
    [Theory]
    [Trait("Item", "P-025")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_failed_action_fails_the_page_and_shows_no_outcome(bool remove)
    {
        var manager = Substitute.For<IDataManagementServiceDelegate>();
        manager.RemoveDemoDataAsync(Arg.Any<CancellationToken>()).Returns(ServiceResult.Failed<bool>("The API answered Forbidden."));
        manager.CreateDemoDataAsync(Arg.Any<CancellationToken>()).Returns(ServiceResult.Failed<bool>("The API answered Forbidden."));
        var viewModel = new DataManagementViewModel(manager, Substitute.For<IAuthServiceDelegate>());

        var failure = await Should.ThrowAsync<InvalidOperationException>(() => remove ? viewModel.RemoveDemoDataAsync() : viewModel.CreateDemoDataAsync());

        failure.Message.ShouldBe("The API answered Forbidden.");
        (viewModel.DemoDataRemoved, viewModel.DemoDataCreated).ShouldBe((false, false));
    }

    /// <summary>DEV-45: "Created" and no refusal when the API sets the demo data up; the refusal's message and no "Created" when it refuses.</summary>
    [Theory]
    [Trait("Item", "P-025")]
    [Trait("Deviation", "DEV-45")]
    [InlineData(true, true, null)]
    [InlineData(false, false, DataManagementViewModel.NotInDemoMode)]
    public async Task Create_shows_created_or_the_refusal(bool answered, bool created, string? refusal)
    {
        var manager = Substitute.For<IDataManagementServiceDelegate>();
        manager.CreateDemoDataAsync(Arg.Any<CancellationToken>()).Returns(ServiceResult.Ok(answered));
        var viewModel = new DataManagementViewModel(manager, Substitute.For<IAuthServiceDelegate>());

        await viewModel.CreateDemoDataAsync();

        (viewModel.DemoDataCreated, viewModel.Refusal).ShouldBe((created, refusal));
    }
}
