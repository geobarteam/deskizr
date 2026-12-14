using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client.Shared.Services;
using Deskizr.Host.TicketDesk.Client.Tickets;
using NSubstitute;
using Shouldly;

namespace Deskizr.Test.Unit.Tickets;

/// <summary>P-016: the search page's view model; a failure of the API shows the error page, as the original's failing action does.</summary>
public sealed class SearchViewModelTests
{
    /// <summary>Written after the code, for the mutation check.</summary>
    [Fact]
    [Trait("Item", "P-016")]
    public async Task A_failed_search_fails_the_page()
    {
        var search = Substitute.For<ISearchServiceDelegate>();
        search.SearchAsync("periscope", Arg.Any<CancellationToken>()).Returns(ServiceResult.Failed<SearchResultsDto>("The API answered Internal Server Error."));
        var viewModel = new SearchViewModel(search, Substitute.For<Microsoft.AspNetCore.Components.NavigationManager>());

        var failure = await Should.ThrowAsync<InvalidOperationException>(() => viewModel.LoadAsync("periscope", CancellationToken.None));

        failure.Message.ShouldBe("The API answered Internal Server Error.");
        viewModel.Results.ShouldBeNull();
    }
}
