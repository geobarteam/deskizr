using System.Net;
using Bunit;
using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client;
using Deskizr.Host.TicketDesk.Client.Tickets;
using Deskizr.Host.TicketDesk.Client.Tickets.Pages;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Http;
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
    private readonly IDataManagementApi api = Substitute.For<IDataManagementApi>();

    public TicketDeskDataManagementPageTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        Services.AddFakeAuthApi();
        Services.RemoveAll<IDataManagementApi>();
        Services.AddSingleton(api);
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
        await api.Received(1).RemoveDemoDataAsync(Arg.Any<CancellationToken>());
        await api.DidNotReceiveWithAnyArgs().CreateDemoDataAsync(default);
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
        await api.Received(1).CreateDemoDataAsync(Arg.Any<CancellationToken>());
    }
}

/// <summary>
/// P-025 on the client's real registrations with its real Refit client, only the network faked: each action is posted to its route on the
/// configured address (DEV-7).
/// </summary>
public sealed class TicketDeskDataManagementClientTests : BunitContext
{
    private readonly List<(HttpMethod Method, Uri? Uri)> requested = [];

    public TicketDeskDataManagementClientTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.ConfigureAll<HttpClientFactoryOptions>(options => options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = new RecordingHandler(requested)));
    }

    [Fact]
    [Trait("Item", "P-025")]
    [Trait("Deviation", "DEV-7")]
    public async Task Each_action_is_posted_to_its_route()
    {
        var manager = Services.GetRequiredService<IDataManagementServiceDelegate>();

        (await manager.RemoveDemoDataAsync(CancellationToken.None)).Error.ShouldBeNull();
        (await manager.CreateDemoDataAsync(CancellationToken.None)).Error.ShouldBeNull();

        requested.ShouldBe([
            (HttpMethod.Post, new Uri("https://localhost:7028/api/admin/data-management/remove-demo-data")),
            (HttpMethod.Post, new Uri("https://localhost:7028/api/admin/data-management/create-demo-data"))]);
    }

    private sealed class RecordingHandler(List<(HttpMethod Method, Uri? Uri)> requested) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            requested.Add((request.Method, request.RequestUri));
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent));
        }
    }
}
