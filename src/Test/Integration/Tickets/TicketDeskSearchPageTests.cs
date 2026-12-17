using System.Net;
using System.Text;
using Bunit;
using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client;
using Deskizr.Host.TicketDesk.Client.Tickets;
using Deskizr.Host.TicketDesk.Client.Tickets.Pages;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Http;
using NSubstitute;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// P-016: the search page rendered with bUnit on the client's real registrations (BR-13), only the API clients and the browser faked: the
/// in-process twin of <c>SearchParityTests</c> for what the page does (<c>Views/Search/Index.cshtml</c>): the term of the address, from its
/// query or its path, asked of the API, and each ticket found shown as the original's panel.
/// </summary>
public sealed class TicketDeskSearchPageTests : BunitContext
{
    private readonly ISearchApi _api = Substitute.For<ISearchApi>();

    public TicketDeskSearchPageTests()
    {
        System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("en-US");
        System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("en-US");
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        Services.AddFakeAuthApi();
        Services.RemoveAll<ISearchApi>();
        Services.AddSingleton(_api);
        JSInterop.Mode = JSRuntimeMode.Loose;
        _api.SearchAsync("periscope", Arg.Any<CancellationToken>()).Returns(new SearchResultsDto("Showing results from all projects", [Found()]));
    }

    [Fact]
    [Trait("Item", "P-016")]
    public void The_term_of_the_query_is_searched_and_each_ticket_found_shown_with_a_link()
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo("/search?term=periscope");

        var cut = Render<SearchPage>();

        cut.WaitForAssertion(() => Texts(cut, "main fieldset .panel.clickable .panel-heading .panel-title").ShouldBe(["Active", "#30", "Test Ticket K1"]));
        Texts(cut, "main fieldset legend").ShouldBe(["Search"]);
        Texts(cut, "main fieldset .alert-info").ShouldBe(["Showing results from all projects"]);
        cut.Find("main fieldset .panel.clickable .panel-heading a").GetAttribute("href").ShouldBe("/ticket/30");
        Texts(cut, "main fieldset .panel.clickable .text-primary").ShouldBe(["Default"]);
        Texts(cut, "main fieldset .panel.clickable .text-muted.text-default > div").ShouldBe(["test", "moretest"]);
        Texts(cut, "main fieldset .panel.clickable .pull-right + div > div").ShouldBe(
            ["Low Priority Software Problem", "Assigned To: Admin User", "Owned By: Regular User", "Updated by HelpDesk User at 12/24/2026 9:30 AM"]);
        cut.Find("main fieldset .panel.clickable .pull-right + div > div:nth-child(2) b").TextContent.ShouldBe("Assigned To:");
        cut.Find("#detailsText").TextContent.Trim().ShouldBe("Some details\n\n...");
    }

    [Fact]
    [Trait("Item", "P-016")]
    public void The_term_of_the_path_is_searched_and_an_unassigned_ticket_is_marked_so()
    {
        _api.SearchAsync("submarine", Arg.Any<CancellationToken>()).Returns(new SearchResultsDto(null, [Found() with { AssignedToName = null, Priority = null, Tags = [] }]));

        var cut = Render<SearchPage>(parameters => parameters.Add(page => page.PathTerm, "submarine"));

        cut.WaitForAssertion(() => cut.Find("main fieldset .panel.clickable .label-warning").TextContent.ShouldBe("Unassigned"));
        Texts(cut, "main fieldset .pull-right + div > div")[0].ShouldBe("Software Problem");
        Texts(cut, "main fieldset .pull-right + div > div")[1].ShouldBe("Assigned To: Unassigned");
        cut.FindAll("main fieldset .alert-info").ShouldBeEmpty();
        cut.FindAll("main fieldset .text-muted.text-default").ShouldBeEmpty();
    }

    /// <summary>A click anywhere on a result's panel opens its ticket (the original's <c>Scripts/ticketdesk/search.js</c>).</summary>
    [Fact]
    [Trait("Item", "P-016")]
    public void A_click_anywhere_on_a_result_panel_opens_its_ticket()
    {
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/search?term=periscope");
        var cut = Render<SearchPage>();
        cut.WaitForAssertion(() => cut.FindAll("main fieldset .panel.clickable").Count.ShouldBe(1));

        cut.Find("main fieldset .panel.clickable").Click();

        navigation.Uri.ShouldBe("http://localhost/ticket/30");
    }

    /// <summary>
    /// The path's term comes before the query's, as MVC binds a route value before the query string (written after the code, for the
    /// mutation check).
    /// </summary>
    [Fact]
    [Trait("Item", "P-016")]
    public void The_term_of_the_path_comes_before_the_term_of_the_query()
    {
        _api.SearchAsync("submarine", Arg.Any<CancellationToken>()).Returns(new SearchResultsDto(null, [Found()]));
        Services.GetRequiredService<NavigationManager>().NavigateTo("/search/submarine?term=periscope");

        var cut = Render<SearchPage>(parameters => parameters.Add(page => page.PathTerm, "submarine"));

        cut.WaitForAssertion(() => cut.FindAll("main fieldset .panel.clickable").Count.ShouldBe(1));
        cut.FindAll("main fieldset .alert-info").ShouldBeEmpty();
    }

    [Fact]
    [Trait("Item", "P-016")]
    public async Task Without_a_term_the_page_asks_nothing_and_shows_only_its_legend()
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo("/search");

        var cut = Render<SearchPage>();

        Texts(cut, "main fieldset legend").ShouldBe(["Search"]);
        cut.FindAll("main fieldset .panel").ShouldBeEmpty();
        await _api.DidNotReceiveWithAnyArgs().SearchAsync(default, default);
    }

    private static SearchResultDto Found() => new(
        30,
        "Test Ticket K1",
        "Active",
        "Default",
        ["test", "moretest"],
        "Low",
        "Software",
        "Problem",
        "Admin User",
        "Regular User",
        "HelpDesk User",
        new DateTimeOffset(2026, 12, 24, 9, 30, 0, TimeSpan.Zero),
        "Some details\n\n...");

    private static List<string> Texts(IRenderedComponent<SearchPage> cut, string selector) =>
        [.. cut.FindAll(selector).Select(element => string.Join(' ', element.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)))];
}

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
