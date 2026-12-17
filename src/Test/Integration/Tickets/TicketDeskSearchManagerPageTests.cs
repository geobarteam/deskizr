using Bunit;
using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client;
using Deskizr.Host.TicketDesk.Client.Tickets.Pages;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// P-017: the search manager page rendered with bUnit on the client's real registrations (BR-13), only the API clients and the browser
/// faked: the in-process twin of <c>SearchManagerParityTests</c> for what the page does (<c>Views/SearchManager/Index.cshtml</c>): the
/// header and the two actions, each asked of the API, and "Removed" or "Populated" after it.
/// </summary>
public sealed class TicketDeskSearchManagerPageTests : BunitContext
{
    private readonly ISearchManagerApi _api = Substitute.For<ISearchManagerApi>();

    public TicketDeskSearchManagerPageTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        Services.AddFakeAuthApi();
        Services.RemoveAll<ISearchManagerApi>();
        Services.AddSingleton(_api);
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    [Trait("Item", "P-017")]
    public void The_page_shows_its_header_and_its_two_actions_and_no_outcome()
    {
        var cut = Render<SearchManagerPage>();

        cut.Find(".contentContainer h2").TextContent.ShouldBe("Manage Search");
        cut.FindAll(".contentContainer > div > button").Select(button => button.TextContent.Trim()).ShouldBe(["Remove Search Index", "Populate Search Index"]);
        cut.FindAll(".contentContainer p span").ShouldBeEmpty();
    }

    [Fact]
    [Trait("Item", "P-017")]
    public async Task Remove_asks_the_api_and_shows_removed()
    {
        var cut = Render<SearchManagerPage>();

        cut.FindAll(".contentContainer > div > button")[0].Click();

        cut.WaitForAssertion(() => cut.FindAll(".contentContainer p span").Select(span => span.TextContent).ShouldBe(["Removed"]));
        await _api.Received(1).RemoveIndexAsync(Arg.Any<CancellationToken>());
        await _api.DidNotReceiveWithAnyArgs().PopulateIndexAsync(default);
    }

    /// <summary>Populate after remove: only "Populated" stands, as the original renders the page again for each action.</summary>
    [Fact]
    [Trait("Item", "P-017")]
    public async Task Populate_asks_the_api_and_shows_only_populated()
    {
        var cut = Render<SearchManagerPage>();
        cut.FindAll(".contentContainer > div > button")[0].Click();
        cut.WaitForAssertion(() => cut.FindAll(".contentContainer p span").Count.ShouldBe(1));

        cut.FindAll(".contentContainer > div > button")[1].Click();

        cut.WaitForAssertion(() => cut.FindAll(".contentContainer p span").Select(span => span.TextContent).ShouldBe(["Populated"]));
        await _api.Received(1).PopulateIndexAsync(Arg.Any<CancellationToken>());
    }
}
