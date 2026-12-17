using System.Net;
using System.Text;
using Bunit;
using Bunit.TestDoubles;
using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client;
using Deskizr.Host.TicketDesk.Client.Tickets;
using Deskizr.Host.TicketDesk.Client.Tickets.Pages;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Http;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Refit;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// P-010: a ticket's page rendered with bUnit on the client's real registrations (BR-13), only the API clients and the browser faked: the
/// in-process twin of <c>TicketViewParityTests</c> for what the page does (<c>Views/Ticket/Index.cshtml</c> and its partials,
/// <c>Scripts/ticketdesk/edit-ticket.js</c>).
/// </summary>
public sealed class TicketDeskTicketPageTests : BunitContext
{
    private readonly ITicketApi _api = Substitute.For<ITicketApi>();

    public TicketDeskTicketPageTests()
    {
        System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("en-US");
        System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("en-US");
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        Services.AddFakeAuthApi();
        Services.RemoveAll<ITicketApi>();
        Services.AddSingleton(_api);
        JSInterop.Mode = JSRuntimeMode.Loose;
        _api.GetTicketAsync(4, Arg.Any<CancellationToken>()).Returns(Ticket());
    }

    [Fact]
    [Trait("Item", "P-010")]
    public void The_page_shows_the_details_the_activity_buttons_the_history_and_the_way_back()
    {
        var cut = Render<TicketPage>(parameters => parameters.Add(page => page.TicketId, 4));

        cut.WaitForAssertion(() => Texts(cut, "#ticketDetailPanel > .panel-heading .panel-title").ShouldBe(["More Info", "#4", "Fourth ticket"]));
        Texts(cut, "#ticketDetailPanel .text-primary").ShouldBe(["NullSoft"]);
        Texts(cut, "#ticketDetailPanel .text-muted.text-default > div").ShouldBe(["test", "moretest"]);
        Texts(cut, "#ticketDetailPanel .container-fluid > .col-xs-12 > div:not(.pull-right) > div").ShouldBe(
            ["High Priority Software Problem", "Assigned To: Unassigned", "Owned By: Regular User", "Updated by HelpDesk User at 12/24/2026 9:30 AM"]);
        cut.Find("#ticketDetailPanel .label-warning").TextContent.ShouldBe("Unassigned");
        cut.Find("#detailsText").InnerHtml.Trim().ShouldBe("<p>Some <strong>details</strong></p>");
        Texts(cut, "#ticketDetailPanel aside label").ShouldBe(
            ["Status", "Due Date", "Target Date", "Resolution Date", "Updated By", "Updated Date", "Status By", "Status Date", "Created By", "Created Date", "Estimated Duration", "Actual Duration", "Subscribers"]);
        Texts(cut, "#ticketDetailPanel aside .row > div").ShouldBe(
            ["More Info", "1/2/2027", "12/31/2026", "", "HelpDesk User", "12/24/2026 9:30 AM", "Admin User", "12/23/2026 8:00 AM", "Regular User", "12/20/2026 7:05 PM", "1.50", "2.25", "Admin UserHelpDesk User"]);
        Texts(cut, "#ticketDetailPanel aside .row:last-child > div > div").ShouldBe(["Admin User", "HelpDesk User"]);
        Texts(cut, "#watch").ShouldBe(["Unwatch"]);
        cut.Find("#watch").GetAttribute("title").ShouldBe("Unwatch Ticket");
        cut.Find("#watch i").ClassList.ShouldContain("fa-eye-slash");
        Texts(cut, "#activityButtonsPanel button").ShouldBe(["Provide Info", "Edit Attachments"]);
        cut.FindAll("#activityButtonsPanel button").Select(button => button.GetAttribute("data-ticket-activity")).ShouldBe(["SupplyMoreInfo", "ModifyAttachments"]);
        cut.FindAll("#attachmentsPanel .panel").ShouldBeEmpty();
        Texts(cut, ".panel:has(> #eventPanel) > .panel-heading").ShouldBe(["Activity"]);
        Texts(cut, "#eventPanel .panel-heading > div:first-child").ShouldBe(["HelpDesk User commented", "Regular User created the ticket"]);
        Texts(cut, "#eventPanel .panel-heading > .text-muted").ShouldBe(["Thursday, December 24, 2026 9:30 AM", "Sunday, December 20, 2026 7:05 PM"]);
        cut.FindAll("#eventPanel .panel-body").Select(body => body.InnerHtml).ShouldBe(["<p>A <b>comment</b></p>"]);
        cut.Find("main > p > a").GetAttribute("href").ShouldBe("/tickets");
        _api.Received(1).GetTicketAsync(4, Arg.Any<CancellationToken>());
    }

    [Fact]
    [Trait("Item", "P-010")]
    public void A_ticket_without_a_due_date_an_assigned_user_or_a_priority_shows_none()
    {
        _api.GetTicketAsync(4, Arg.Any<CancellationToken>()).Returns(Ticket() with
        {
            AssignedToName = "Admin User",
            Priority = null,
            DueDate = null,
            Subscribers = [],
            IsSubscribed = false,
            Files = ["notes.txt", "b-list.csv"],
        });

        var cut = Render<TicketPage>(parameters => parameters.Add(page => page.TicketId, 4));

        cut.WaitForAssertion(() => Texts(cut, "#ticketDetailPanel .container-fluid > .col-xs-12 > div:not(.pull-right) > div")[0].ShouldBe("Software Problem"));
        Texts(cut, "#ticketDetailPanel .container-fluid > .col-xs-12 > div:not(.pull-right) > div")[1].ShouldBe("Assigned To: Admin User");
        cut.FindAll("#ticketDetailPanel .label-warning").ShouldBeEmpty();
        Texts(cut, "#ticketDetailPanel aside .row > div")[1].ShouldBe(string.Empty);
        Texts(cut, "#watch").ShouldBe(["Watch"]);
        cut.Find("#watch").GetAttribute("title").ShouldBe("Watch Ticket");
        cut.Find("#watch i").ClassList.ShouldContain("fa-eye");
        Texts(cut, "#attachmentsPanel .panel-heading").ShouldBe(["Files:"]);
        Texts(cut, "#attachmentsPanel li a").ShouldBe(["notes.txt", "b-list.csv"]);
        cut.Find("#attachmentsPanel li a").GetAttribute("href").ShouldBe("https://localhost:7028/api/file/4/notes.txt");
    }

    /// <summary>An owner who is no user is named by nothing (written after the code, for the mutation check).</summary>
    [Fact]
    [Trait("Item", "P-010")]
    public void An_owner_who_is_no_user_is_named_by_nothing()
    {
        _api.GetTicketAsync(4, Arg.Any<CancellationToken>()).Returns(Ticket() with { OwnerName = null });

        var cut = Render<TicketPage>(parameters => parameters.Add(page => page.TicketId, 4));

        cut.WaitForAssertion(() => Texts(cut, "#ticketDetailPanel .container-fluid > .col-xs-12 > div:not(.pull-right) > div")[2].ShouldBe("Owned By:"));
    }

    [Fact]
    [Trait("Item", "P-010")]
    public void The_watch_button_changes_the_subscription_and_shows_the_ticket_again()
    {
        _api.ChangeSubscriptionAsync(4, Arg.Any<CancellationToken>()).Returns(new TicketSubscriptionDto(false));
        var cut = Render<TicketPage>(parameters => parameters.Add(page => page.TicketId, 4));
        cut.WaitForAssertion(() => Texts(cut, "#watch").ShouldBe(["Unwatch"]));
        _api.GetTicketAsync(4, Arg.Any<CancellationToken>()).Returns(Ticket() with { Subscribers = ["Admin User"], IsSubscribed = false });

        cut.Find("#watch").Click();

        cut.WaitForAssertion(() => Texts(cut, "#watch").ShouldBe(["Watch"]));
        Texts(cut, "#ticketDetailPanel aside .row:last-child > div > div").ShouldBe(["Admin User"]);
        _api.Received(1).ChangeSubscriptionAsync(4, Arg.Any<CancellationToken>());
        _api.Received(2).GetTicketAsync(4, Arg.Any<CancellationToken>());
    }

    [Fact]
    [Trait("Item", "P-010")]
    public async Task A_ticket_that_does_not_exist_goes_to_the_ticket_center()
    {
        _api.GetTicketAsync(9, Arg.Any<CancellationToken>()).ThrowsAsync(await NotFoundAsync());
        var navigation = Services.GetRequiredService<BunitNavigationManager>();

        Render<TicketPage>(parameters => parameters.Add(page => page.TicketId, 9));

        navigation.Uri.ShouldBe("http://localhost/tickets");
    }

    [Fact]
    [Trait("Item", "P-010")]
    public void No_ticket_goes_to_the_ticket_center()
    {
        var navigation = Services.GetRequiredService<BunitNavigationManager>();

        Render<TicketPage>();

        navigation.Uri.ShouldBe("http://localhost/tickets");
        _api.DidNotReceiveWithAnyArgs().GetTicketAsync(default, default);
    }

    [Fact]
    [Trait("Item", "P-010")]
    public void A_failure_of_the_api_shows_the_error_page()
    {
        _api.GetTicketAsync(4, Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException("down"));

        Should.Throw<InvalidOperationException>(() => Render<TicketPage>(parameters => parameters.Add(page => page.TicketId, 4)));
    }

    private static async Task<ApiException> NotFoundAsync()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "https://localhost:7028/api/ticket/9");
        using var response = new HttpResponseMessage(HttpStatusCode.NotFound) { RequestMessage = request };
        return await ApiException.Create(request, HttpMethod.Get, response, new RefitSettings());
    }

    private static List<string> Texts(IRenderedComponent<TicketPage> cut, string selector) =>
        [.. cut.FindAll(selector).Select(element => string.Join(' ', element.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)))];

    private static TicketDto Ticket() => new(
        TicketId: 4,
        Title: "Fourth ticket",
        TicketStatus: "MoreInfo",
        TicketStatusName: "More Info",
        ProjectName: "NullSoft",
        Tags: ["test", "moretest"],
        Priority: "High",
        Category: "Software",
        TicketType: "Problem",
        AssignedToName: null,
        OwnerName: "Regular User",
        LastUpdateByName: "HelpDesk User",
        LastUpdateDate: new DateTimeOffset(2026, 12, 24, 9, 30, 0, TimeSpan.FromHours(1)),
        CurrentStatusSetByName: "Admin User",
        CurrentStatusDate: new DateTimeOffset(2026, 12, 23, 8, 0, 0, TimeSpan.FromHours(1)),
        CreatedByName: "Regular User",
        CreatedDate: new DateTimeOffset(2026, 12, 20, 19, 5, 0, TimeSpan.FromHours(1)),
        DueDate: new DateTimeOffset(2027, 1, 2, 0, 0, 0, TimeSpan.FromHours(1)),
        TargetDate: new DateTimeOffset(2026, 12, 31, 0, 0, 0, TimeSpan.FromHours(1)),
        ResolutionDate: null,
        EstimatedDuration: 1.50m,
        ActualDuration: 2.25m,
        DetailsHtml: "<p>Some <strong>details</strong></p>",
        Subscribers: ["Admin User", "HelpDesk User"],
        IsSubscribed: true,
        Activities: [new("SupplyMoreInfo", "Provide Info"), new("ModifyAttachments", "Edit Attachments")],
        Events:
        [
            new("HelpDesk User", "commented", new DateTimeOffset(2026, 12, 24, 9, 30, 0, TimeSpan.FromHours(1)), "<p>A <b>comment</b></p>"),
            new("Regular User", "created the ticket", new DateTimeOffset(2026, 12, 20, 19, 5, 0, TimeSpan.FromHours(1)), null),
        ],
        Files: []);
}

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
