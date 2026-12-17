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
/// P-025: the demo data page rendered with bUnit on the client's real registrations (BR-13), only the API clients and the browser faked:
/// the in-process twin of <c>DemoDataParityTests</c> for what the page does (<c>Views/DataManagement/Demo.cshtml</c>): the header and the
/// two actions, each asked of the API, and "Removed" or "Created" after it.
/// </summary>
public sealed class TicketDeskDataManagementPageTests : BunitContext
{
    private readonly IDataManagementApi _api = Substitute.For<IDataManagementApi>();

    public TicketDeskDataManagementPageTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        Services.AddFakeAuthApi();
        Services.RemoveAll<IDataManagementApi>();
        Services.AddSingleton(_api);
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    [Trait("Item", "P-025")]
    public void The_page_shows_its_header_and_its_two_actions_and_no_outcome()
    {
        var cut = Render<DataManagementPage>();

        cut.Find(".contentContainer h2").TextContent.ShouldBe("Manage Demo Data");
        cut.FindAll(".contentContainer > div > button").Select(button => button.TextContent.Trim()).ShouldBe(["Remove Demo Data", "Create Demo Data"]);
        cut.FindAll(".contentContainer span").ShouldBeEmpty();
    }

    [Fact]
    [Trait("Item", "P-025")]
    public async Task Remove_asks_the_api_and_shows_removed()
    {
        var cut = Render<DataManagementPage>();

        cut.FindAll(".contentContainer > div > button")[0].Click();

        cut.WaitForAssertion(() => cut.FindAll(".contentContainer span").Select(span => span.TextContent).ShouldBe(["Removed"]));
        await _api.Received(1).RemoveDemoDataAsync(Arg.Any<CancellationToken>());
        await _api.DidNotReceiveWithAnyArgs().CreateDemoDataAsync(default);
    }

    /// <summary>Create after remove: only "Created" stands, as the original renders the page again for each action.</summary>
    [Fact]
    [Trait("Item", "P-025")]
    public async Task Create_asks_the_api_and_shows_only_created()
    {
        var cut = Render<DataManagementPage>();
        cut.FindAll(".contentContainer > div > button")[0].Click();
        cut.WaitForAssertion(() => cut.FindAll(".contentContainer span").Count.ShouldBe(1));

        cut.FindAll(".contentContainer > div > button")[1].Click();

        cut.WaitForAssertion(() => cut.FindAll(".contentContainer span").Select(span => span.TextContent).ShouldBe(["Created"]));
        await _api.Received(1).CreateDemoDataAsync(Arg.Any<CancellationToken>());
    }
}

