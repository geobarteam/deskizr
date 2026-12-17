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

/// <summary>P-010: the ticket page's calls through the real Refit client, only the network faked: their routes and their JSON.</summary>
public sealed class TicketDeskTicketClientTests : BunitContext
{
    private readonly TicketNetwork _network = new();

    public TicketDeskTicketClientTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        Services.ConfigureAll<HttpClientFactoryOptions>(options => options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = _network));
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    [Trait("Item", "P-010")]
    public async Task The_ticket_calls_take_their_routes_and_read_the_answers()
    {
        var tickets = Services.GetRequiredService<ITicketServiceDelegate>();

        var ticket = await tickets.GetTicketAsync(5, CancellationToken.None);
        var missing = await tickets.GetTicketAsync(404, CancellationToken.None);
        var subscription = await tickets.ChangeSubscriptionAsync(5, CancellationToken.None);

        ticket.Error.ShouldBeNull();
        ticket.Value!.Title.ShouldBe("Fifth");
        ticket.Value.Activities.ShouldBe([new TicketActivityDto("AddComment", "Comment")]);
        ticket.Value.Events.Single().EventDate.ShouldBe(new DateTimeOffset(2026, 12, 20, 19, 5, 0, TimeSpan.FromHours(1)));
        missing.Error.ShouldBeNull();
        missing.Value.ShouldBeNull();
        subscription.Value!.IsSubscribed.ShouldBeTrue();
        _network.Requests.ShouldBe([
            "GET https://localhost:7028/api/ticket/5",
            "GET https://localhost:7028/api/ticket/404",
            "POST https://localhost:7028/api/ticket/5/change-subscription",
        ]);
    }

    /// <summary>The network: it answers the routes as the API does, 404 for ticket 404, and keeps what was asked.</summary>
    private sealed class TicketNetwork : HttpMessageHandler
    {
        private const string TicketJson = """
            {"ticketId":5,"title":"Fifth","ticketStatus":"Active","ticketStatusName":"Active","projectName":"Default","tags":[],"priority":null,
             "category":"Software","ticketType":"Problem","assignedToName":null,"ownerName":"Regular User","lastUpdateByName":null,
             "lastUpdateDate":"2026-12-20T19:05:00+01:00","currentStatusSetByName":null,"currentStatusDate":"2026-12-20T19:05:00+01:00",
             "createdByName":null,"createdDate":"2026-12-20T19:05:00+01:00","dueDate":null,"targetDate":null,"resolutionDate":null,
             "estimatedDuration":null,"actualDuration":null,"detailsHtml":"<p>x</p>","subscribers":[],"isSubscribed":false,
             "activities":[{"name":"AddComment","displayName":"Comment"}],
             "events":[{"eventByName":"Regular User","eventDescription":"created the ticket","eventDate":"2026-12-20T19:05:00+01:00","commentHtml":null}],
             "files":[]}
            """;

        public List<string> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add($"{request.Method} {request.RequestUri}");
            var (status, json) = request.RequestUri!.AbsolutePath switch
            {
                "/api/ticket/404" => (HttpStatusCode.NotFound, """{"title":"No ticket 404.","status":404}"""),
                "/api/ticket/5/change-subscription" => (HttpStatusCode.OK, """{"isSubscribed":true}"""),
                _ => (HttpStatusCode.OK, TicketJson),
            };
            return Task.FromResult(new HttpResponseMessage(status)
            {
                RequestMessage = request,
                Content = new StringContent(json, Encoding.UTF8, status == HttpStatusCode.OK ? "application/json" : "application/problem+json"),
            });
        }
    }
}
