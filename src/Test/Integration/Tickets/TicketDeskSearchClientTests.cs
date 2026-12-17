using System.Net;
using System.Text;
using Bunit;
using Deskizr.Host.TicketDesk.Client;
using Deskizr.Host.TicketDesk.Client.Tickets;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// P-016 on the client's real registrations with its real Refit client, only the network faked: the search is asked of the API's search
/// route with the term, on the configured address, and read through the client's own JSON context.
/// </summary>
public sealed class TicketDeskSearchClientTests : BunitContext
{
    private readonly RecordingHandler _network = new();

    public TicketDeskSearchClientTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.ConfigureAll<HttpClientFactoryOptions>(options => options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = _network));
    }

    [Fact]
    [Trait("Item", "P-016")]
    public async Task The_search_is_asked_of_the_search_route_with_the_term()
    {
        var result = await Services.GetRequiredService<ISearchServiceDelegate>().SearchAsync("p0 b", CancellationToken.None);

        result.Error.ShouldBeNull();
        result.Value.ShouldNotBeNull();
        result.Value.ProjectLine.ShouldBe("Showing results from all projects");
        result.Value.Tickets.Select(ticket => (ticket.TicketId, ticket.Title, ticket.DetailsText)).ShouldBe([(30, "Test Ticket K1", "Some details")]);
        _network.Requested.ShouldBe([new Uri("https://localhost:7028/api/search?term=p0%20b")]);
    }

    /// <summary>The network: it answers the API's JSON for one ticket found and keeps what was asked.</summary>
    private sealed class RecordingHandler : HttpMessageHandler
    {
        public List<Uri?> Requested { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requested.Add(request.RequestUri);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """{"projectLine":"Showing results from all projects","tickets":[{"ticketId":30,"title":"Test Ticket K1","ticketStatusName":"Active","projectName":"Default","tags":["test"],"priority":"Low","category":"Software","ticketType":"Problem","assignedToName":null,"ownerName":"Regular User","lastUpdateByName":"HelpDesk User","lastUpdateDate":"2026-12-24T09:30:00+00:00","detailsText":"Some details"}]}""",
                    Encoding.UTF8,
                    "application/json"),
            });
        }
    }
}
