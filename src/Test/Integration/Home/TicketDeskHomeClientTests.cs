using System.Net;
using System.Text;
using Bunit;
using Deskizr.Host.TicketDesk.Client;
using Deskizr.Host.TicketDesk.Client.Home.Pages;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Shouldly;

namespace Deskizr.Test.Integration.Home;

/// <summary>
/// P-001: the home page on the client's real registrations with its real Refit client, only the network faked: the client asks
/// the API's hosting route, on the configured address, and reads its JSON answer through the client's own JSON context.
/// </summary>
public sealed class TicketDeskHomeClientTests : BunitContext
{
    private readonly RecordingHandler _network = new();

    public TicketDeskHomeClientTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/", ["ticketdesk:HomeEnabled"] = "true" })
            .Build();
        Services.AddClient(configuration);
        // The network stands in for every client's primary handler, after the client's own registrations configured theirs.
        Services.ConfigureAll<HttpClientFactoryOptions>(options => options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = _network));
    }

    [Fact]
    [Trait("Item", "P-001")]
    public void The_home_page_asks_the_API_s_hosting_route_and_greets_an_Azure_host()
    {
        var cut = Render<HomePage>();

        cut.WaitForAssertion(() => cut.Find("[data-azure] .mud-alert-message").TextContent.ShouldBe("Congratulations! You appear to be running in Azure."));
        _network.Requested.ShouldBe([new Uri("https://localhost:7028/api/home/hosting")]);
    }

    /// <summary>The network: it answers the API's JSON for an API on an Azure App Service and keeps what was asked.</summary>
    private sealed class RecordingHandler : HttpMessageHandler
    {
        public List<Uri?> Requested { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requested.Add(request.RequestUri);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"onAzureAppService":true}""", Encoding.UTF8, "application/json"),
            });
        }
    }
}
