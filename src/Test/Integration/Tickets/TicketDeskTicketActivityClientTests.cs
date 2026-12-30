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

/// <summary>P-012: the activity calls through the real Refit client, only the network faked: their routes, their JSON and the refusal.</summary>
public sealed class TicketDeskTicketActivityClientTests : BunitContext
{
    private readonly ActivityNetwork _network = new();

    public TicketDeskTicketActivityClientTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        Services.ConfigureAll<HttpClientFactoryOptions>(options => options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = _network));
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    [Trait("Item", "P-012")]
    public async Task The_activity_calls_take_their_routes_and_read_the_answers()
    {
        var tickets = Services.GetRequiredService<ITicketServiceDelegate>();

        var form = await tickets.GetActivityFormAsync(5, "Assign", CancellationToken.None);
        var done = await tickets.PerformActivityAsync(5, "Assign", new TicketActivityValues("c", "a", "High", false), CancellationToken.None);
        var refused = await tickets.PerformActivityAsync(403, "Assign", new TicketActivityValues(null, null, null, false), CancellationToken.None);

        form.Error.ShouldBeNull();
        form.Value!.AssignedUsers.ShouldBe([new UserOptionDto("a", "Admin User")]);
        form.Value.Priority.ShouldBe("Low");
        (done.Error, done.Value).ShouldBe(((string?)null, true));
        (refused.Error, refused.Value).ShouldBe(((string?)null, false));
        _network.Requests.ShouldBe([
            "GET https://localhost:7028/api/ticket/5/activity/Assign",
            """POST https://localhost:7028/api/ticket/5/activity/Assign {"comment":"c","assignedTo":"a","priority":"High","reactivate":false}""",
            """POST https://localhost:7028/api/ticket/403/activity/Assign {"comment":null,"assignedTo":null,"priority":null,"reactivate":false}""",
        ]);
    }

    /// <summary>The network: it answers the routes as the API does, 403 for ticket 403, and keeps what was asked.</summary>
    private sealed class ActivityNetwork : HttpMessageHandler
    {
        public List<string> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? string.Empty : " " + await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add($"{request.Method} {request.RequestUri}{body}");
            if (request.Method == HttpMethod.Get)
            {
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    RequestMessage = request,
                    Content = new StringContent(
                        """{"activity":"Assign","displayName":"Assign","commentRequired":false,"isHtml":true,"assignedUsers":[{"id":"a","displayName":"Admin User"}],"priorities":["High"],"priority":"Low"}""",
                        Encoding.UTF8,
                        "application/json"),
                };
            }

            return request.RequestUri!.AbsolutePath.StartsWith("/api/ticket/403/", StringComparison.Ordinal)
                ? new HttpResponseMessage(HttpStatusCode.Forbidden) { RequestMessage = request, Content = new StringContent("""{"title":"Not authorized.","status":403}""", Encoding.UTF8, "application/problem+json") }
                : new HttpResponseMessage(HttpStatusCode.NoContent) { RequestMessage = request };
        }
    }
}
