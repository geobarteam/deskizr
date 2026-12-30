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

/// <summary>P-011: the new ticket page's calls through the real Refit client, only the network faked: their routes and their JSON.</summary>
public sealed class TicketDeskNewTicketClientTests : BunitContext
{
    private readonly NewTicketNetwork _network = new();

    public TicketDeskNewTicketClientTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        Services.ConfigureAll<HttpClientFactoryOptions>(options => options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = _network));
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    [Trait("Item", "P-011")]
    public async Task The_new_ticket_calls_take_their_routes_and_read_the_answers()
    {
        var tickets = Services.GetRequiredService<ITicketServiceDelegate>();

        var form = await tickets.GetNewTicketFormAsync(CancellationToken.None);
        var created = await tickets.CreateTicketAsync(new NewTicket { Title = "Printer" }, CancellationToken.None);
        var refused = await tickets.CreateTicketAsync(new NewTicket { Title = "refused" }, CancellationToken.None);

        form.Error.ShouldBeNull();
        (form.Value!.ProjectId, form.Value.Owner, form.Value.Owners!.Single().DisplayName, form.Value.Priorities).ShouldBe((3, "u1", "User One", (string[]?)null));
        created.Value!.TicketId.ShouldBe(42);
        created.Errors.ShouldBeEmpty();
        refused.Value.ShouldBeNull();
        refused.Errors.ShouldBe([new KeyValuePair<string, string>("Title", "Too long."), new KeyValuePair<string, string>(string.Empty, "Refused.")]);
        _network.Requests.ShouldBe([
            "GET https://localhost:7028/api/ticket/new",
            """POST https://localhost:7028/api/ticket/new {"projectId":null,"title":"Printer","ticketType":null,"category":null,"priority":null,"affectsCustomer":false,"dueDate":null,"targetDate":null,"resolutionDate":null,"estimatedDuration":null,"actualDuration":null,"tagList":null,"details":null,"isHtml":false,"owner":null,"assignedTo":null}""",
            """POST https://localhost:7028/api/ticket/new {"projectId":null,"title":"refused","ticketType":null,"category":null,"priority":null,"affectsCustomer":false,"dueDate":null,"targetDate":null,"resolutionDate":null,"estimatedDuration":null,"actualDuration":null,"tagList":null,"details":null,"isHtml":false,"owner":null,"assignedTo":null}""",
        ]);
    }

    /// <summary>
    /// A refusal without field messages is one message of the whole form: the problem's title, the status of an answer that is no
    /// problem, or the API out of reach (written after the code, for the mutation check).
    /// </summary>
    [Fact]
    [Trait("Item", "P-011")]
    public async Task A_refusal_without_field_messages_is_one_message_of_the_form()
    {
        var tickets = Services.GetRequiredService<ITicketServiceDelegate>();

        var conflict = await tickets.CreateTicketAsync(new NewTicket { Title = "conflict" }, CancellationToken.None);
        var failed = await tickets.CreateTicketAsync(new NewTicket { Title = "failed" }, CancellationToken.None);
        var down = await tickets.CreateTicketAsync(new NewTicket { Title = "down" }, CancellationToken.None);
        var odd = await tickets.CreateTicketAsync(new NewTicket { Title = "odd" }, CancellationToken.None);

        conflict.Errors.ShouldBe([new KeyValuePair<string, string>(string.Empty, "Taken.")]);
        failed.Errors.ShouldBe([new KeyValuePair<string, string>(string.Empty, "The API answered Internal Server Error.")]);
        down.Errors.ShouldBe([new KeyValuePair<string, string>(string.Empty, "The API could not be reached.")]);
        odd.Errors.ShouldBe([new KeyValuePair<string, string>(string.Empty, "The API answered with an error.")]);
    }

    /// <summary>The network: it answers the routes as the API does, 400 for the title refused, and keeps what was asked.</summary>
    private sealed class NewTicketNetwork : HttpMessageHandler
    {
        public List<string> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? string.Empty : " " + await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add($"{request.Method} {request.RequestUri}{body}");
            if (body.Contains("\"down\"", StringComparison.Ordinal))
            {
                throw new HttpRequestException("down");
            }

            if (body.Contains("\"odd\"", StringComparison.Ordinal))
            {
                // A status no standard names has no reason phrase.
                return new HttpResponseMessage((HttpStatusCode)599) { RequestMessage = request, Content = new StringContent("odd", Encoding.UTF8, "text/plain") };
            }

            if (body.Contains("\"conflict\"", StringComparison.Ordinal) || body.Contains("\"failed\"", StringComparison.Ordinal))
            {
                var conflict = body.Contains("\"conflict\"", StringComparison.Ordinal);
                return new HttpResponseMessage(conflict ? HttpStatusCode.Conflict : HttpStatusCode.InternalServerError)
                {
                    RequestMessage = request,
                    ReasonPhrase = conflict ? "Conflict" : "Internal Server Error",
                    Content = conflict
                        ? new StringContent("""{"title":"Taken.","status":409}""", Encoding.UTF8, "application/problem+json")
                        : new StringContent("failed", Encoding.UTF8, "text/plain"),
                };
            }

            var (status, json) = (request.Method.Method, body.Contains("refused", StringComparison.Ordinal)) switch
            {
                ("GET", _) => (HttpStatusCode.OK, """
                    {"isHtml":true,"isMultiProject":true,"projectId":3,"projects":[{"projectId":3,"projectName":"P"}],"ticketTypes":["T"],"categories":["C"],
                     "priorities":null,"allowEditTags":true,"owners":[{"id":"u1","displayName":"User One"}],"owner":"u1","assignedUsers":null,"demoMode":false}
                    """),
                (_, true) => (HttpStatusCode.BadRequest, """{"title":"One or more validation errors occurred.","status":400,"errors":{"Title":["Too long."],"":["Refused."]}}"""),
                _ => (HttpStatusCode.OK, """{"ticketId":42}"""),
            };
            return new HttpResponseMessage(status)
            {
                RequestMessage = request,
                Content = new StringContent(json, Encoding.UTF8, status == HttpStatusCode.OK ? "application/json" : "application/problem+json"),
            };
        }
    }
}
