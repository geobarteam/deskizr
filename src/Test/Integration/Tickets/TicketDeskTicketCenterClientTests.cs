using System.Net;
using System.Text;
using Bunit;
using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client;
using Deskizr.Host.TicketDesk.Client.Tickets;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// P-008: the tickets API's client on the client's real registrations with its real Refit client, only the network faked: the ticket
/// center's routes and the JSON both ways.
/// </summary>
public sealed class TicketDeskTicketCenterClientTests : BunitContext
{
    private readonly ListNetwork _network = new();

    public TicketDeskTicketCenterClientTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        Services.ConfigureAll<HttpClientFactoryOptions>(options => options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = _network));
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    [Trait("Item", "P-008")]
    public async Task The_ticket_center_calls_take_their_routes_and_read_the_answers()
    {
        var tickets = Services.GetRequiredService<ITicketsServiceDelegate>();

        var first = await tickets.GetTicketListAsync(null, 1, CancellationToken.None);
        first.Error.ShouldBeNull();
        first.Value!.Tickets.Single().OwnerName.ShouldBe("Regular User");
        (await tickets.GetTicketListAsync("opentickets", 2, CancellationToken.None)).Value!.ListName.ShouldBe("opentickets");
        (await tickets.FilterTicketListAsync(new FilterTicketList("opentickets", 10, "Open", "anyone", "unassigned"), CancellationToken.None)).Error.ShouldBeNull();
        (await tickets.SortTicketListAsync(new SortTicketList("opentickets", 2, "Title", true), CancellationToken.None)).Error.ShouldBeNull();
        (await tickets.ResetTicketListsAsync(CancellationToken.None)).Value.ShouldBeTrue();

        _network.Requests.ShouldBe([
            ("GET https://localhost:7028/api/tickets/list?page=1", null),
            ("GET https://localhost:7028/api/tickets/list?listName=opentickets&page=2", null),
            ("POST https://localhost:7028/api/tickets/filter", """{"listName":"opentickets","pageSize":10,"ticketStatus":"Open","owner":"anyone","assignedTo":"unassigned"}"""),
            ("POST https://localhost:7028/api/tickets/sort", """{"listName":"opentickets","page":2,"columnName":"Title","isMultiSort":true}"""),
            ("POST https://localhost:7028/api/tickets/reset-user-lists", null),
        ]);
    }

    /// <summary>The network: it answers every route of the ticket center as the API does, and keeps what was asked.</summary>
    private sealed class ListNetwork : HttpMessageHandler
    {
        private const string Answer = """
            {"listName":"opentickets","lists":[{"listName":"opentickets","displayName":"Open Tickets"}],"sortColumns":[{"columnName":"Title","descending":false}],
             "filter":{"pageSize":20,"ticketStatus":"Open","owner":"anyone","assignedTo":"anyone","ticketStatusDisabled":true,"ownerDisabled":false,"assignedToDisabled":false},
             "tickets":[{"ticketId":1,"title":"One","projectName":"Default","ticketStatus":"Active","ownerName":"Regular User","assignedToName":null,"ticketType":"Problem",
               "category":"Hardware","priority":"Low","targetDate":null,"dueDate":null,"createdDate":"2026-12-12T00:00:00+01:00","lastUpdateDate":"2026-12-12T00:00:00+01:00","isDue":false,"isOverDue":false}],
             "page":1,"pageCount":1,"totalItemCount":1,"displayProjects":true,"owners":[],"assignedUsers":[]}
            """;

        public List<(string Line, string? Body)> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add(($"{request.Method} {request.RequestUri}", body));
            return request.RequestUri!.AbsolutePath == "/api/tickets/reset-user-lists"
                ? new HttpResponseMessage(HttpStatusCode.NoContent) { RequestMessage = request }
                : new HttpResponseMessage(HttpStatusCode.OK) { RequestMessage = request, Content = new StringContent(Answer, Encoding.UTF8, "application/json") };
        }
    }
}
