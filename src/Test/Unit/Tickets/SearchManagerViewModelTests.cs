using Deskizr.Host.TicketDesk.Client.Shared.Services;
using Deskizr.Host.TicketDesk.Client.Tickets;
using NSubstitute;
using Shouldly;

namespace Deskizr.Test.Unit.Tickets;

/// <summary>P-017: the search manager's view model; a failed action shows the error page, as the original's failing action does, and no outcome.</summary>
public sealed class SearchManagerViewModelTests
{
    [Theory]
    [Trait("Item", "P-017")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_failed_action_fails_the_page_and_shows_no_outcome(bool remove)
    {
        var manager = Substitute.For<ISearchManagerServiceDelegate>();
        manager.RemoveIndexAsync(Arg.Any<CancellationToken>()).Returns(ServiceResult.Failed<bool>("The API answered Forbidden."));
        manager.PopulateIndexAsync(Arg.Any<CancellationToken>()).Returns(ServiceResult.Failed<bool>("The API answered Forbidden."));
        var viewModel = new SearchManagerViewModel(manager);

        var failure = await Should.ThrowAsync<InvalidOperationException>(() => remove ? viewModel.RemoveIndexAsync() : viewModel.PopulateIndexAsync());

        failure.Message.ShouldBe("The API answered Forbidden.");
        (viewModel.IndexRemoved, viewModel.IndexPopulated).ShouldBe((false, false));
    }
}
