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

/// <summary>P-013: Edit's post through the real Refit client, only the network faked: its route, its JSON, and a refusal's field messages.</summary>
public sealed class TicketDeskTicketEditClientTests : BunitContext
{
    private readonly EditNetwork _network = new();

    public TicketDeskTicketEditClientTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        Services.ConfigureAll<HttpClientFactoryOptions>(options => options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = _network));
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    [Trait("Item", "P-013")]
    public async Task Edit_takes_the_activity_route_and_reads_a_refusal_by_field()
    {
        var tickets = Services.GetRequiredService<ITicketServiceDelegate>();
        var values = new TicketActivityValues("c", null, null, false, new TicketEditValues(1, "T", "Problem", "Software", null, "a,b", "", "", "", "abc", "", "D", null));

        var refused = await tickets.EditTicketAsync(400, values, CancellationToken.None);
        var done = await tickets.EditTicketAsync(5, values, CancellationToken.None);

        refused.Errors.ShouldBe([new KeyValuePair<string, string>("EstimatedDuration", "The value 'abc' is invalid.")]);
        (done.Value, done.Errors.Count).ShouldBe((true, 0));
        _network.Requests[1].ShouldBe(
            """POST https://localhost:7028/api/ticket/5/activity/EditTicketInfo {"comment":"c","assignedTo":null,"priority":null,"reactivate":false,"edit":{"projectId":1,"title":"T","ticketType":"Problem","category":"Software","priority":null,"tagList":"a,b","dueDate":"","targetDate":"","resolutionDate":"","estimatedDuration":"abc","actualDuration":"","details":"D","owner":null}}""");
    }

    /// <summary>The network: 400 with a field's message for ticket 400, 204 otherwise, and keeps what was asked.</summary>
    private sealed class EditNetwork : HttpMessageHandler
    {
        public List<string> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add($"{request.Method} {request.RequestUri} {await request.Content!.ReadAsStringAsync(cancellationToken)}");
            return request.RequestUri!.AbsolutePath.StartsWith("/api/ticket/400/", StringComparison.Ordinal)
                ? new HttpResponseMessage(HttpStatusCode.BadRequest)
                {
                    RequestMessage = request,
                    Content = new StringContent("""{"title":"One or more validation errors occurred.","status":400,"errors":{"EstimatedDuration":["The value 'abc' is invalid."]}}""", Encoding.UTF8, "application/problem+json"),
                }
                : new HttpResponseMessage(HttpStatusCode.NoContent) { RequestMessage = request };
        }
    }
}
