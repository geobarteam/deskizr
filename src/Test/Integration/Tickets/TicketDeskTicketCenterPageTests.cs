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
/// P-008: the ticket center rendered with bUnit on the client's real registrations (BR-13), only the API clients and the browser faked:
/// the in-process twin of <c>TicketCenterParityTests</c> for what the page does (<c>Views/TicketCenter/</c>, <c>Scripts/ticketdesk/ticketcenter.js</c>).
/// </summary>
public sealed class TicketDeskTicketCenterPageTests : BunitContext
{
    private readonly ITicketsApi _api = Substitute.For<ITicketsApi>();

    public TicketDeskTicketCenterPageTests()
    {
        // The original's dates in the culture of its demo, US English.
        System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("en-US");
        System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("en-US");
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        Services.AddFakeAuthApi();
        Services.RemoveAll<ITicketsApi>();
        Services.AddSingleton(_api);
        JSInterop.Mode = JSRuntimeMode.Loose;
        _api.GetTicketListAsync(Arg.Any<string?>(), Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(List(page: 1));
    }

    [Fact]
    [Trait("Item", "P-008")]
    public void The_page_shows_the_menu_the_sorted_headers_the_rows_the_filters_and_the_pager()
    {
        var cut = Render<TicketCenterPage>(parameters => parameters.Add(page => page.ListName, "opentickets"));

        cut.WaitForAssertion(() => Texts(cut, ".menulist li.small a").ShouldBe(["Unassigned", "Open Tickets"]));
        cut.FindAll(".menulist li.small a").Select(link => link.GetAttribute("href")).ShouldBe(["/tickets/unassigned", "/tickets/opentickets"]);
        Texts(cut, ".menulist li.active a").ShouldBe(["Open Tickets"]);
        Texts(cut, "#ticketList thead th").ShouldBe(
            ["ID", "Title", "Status[1]", "Owner", "Assigned", "Type", "Category", "Priority", "Target[2]", "Due", "Created", "Updated[3]"]);
        cut.FindAll("#ticketList thead th img").Select(image => $"{image.GetAttribute("src")} {image.GetAttribute("alt")}")
            .ShouldBe(["/Content/Images/arrow_top.png Ascending", "/Content/Images/arrow_top.png Ascending", "/Content/Images/arrow_down.png Descending"]);
        cut.FindAll("#ticketList thead th a").Select(link => link.GetAttribute("title")).Distinct()
            .ShouldBe(["[shift+click] to add or remove columns from the sort"]);
        Rows(cut).ShouldBe([
            "#4 Fourth MoreInfo ticket Default|More Info|Regular User|Admin User|Problem|Software|High|1/2/2027|12/24/2026",
            "#5 Fifth ticket Default|Closed|||Question|Hardware|||",
        ]);
        cut.FindAll("#ticketList tbody tr").Select(row => row.ClassName).ShouldBe(["clickable due", "clickable overdue"]);
        cut.Find("#ticketList tbody a").GetAttribute("href").ShouldBe("/ticket/4");
        Texts(cut, "#ticketList #PageSize + label").ShouldBe(["of 36"]);
        Selected(cut, "#TicketStatus").ShouldBe("Open");
        cut.Find("#TicketStatus").HasAttribute("disabled").ShouldBeTrue();
        cut.Find("#Owner").HasAttribute("disabled").ShouldBeFalse();
        cut.Find("#AssignedTo").HasAttribute("disabled").ShouldBeFalse();
        Texts(cut, "#TicketStatus option").ShouldBe(["-- any --", "-- open --", "Active", "More Info", "Resolved", "Closed"]);
        Texts(cut, "#Owner option").ShouldBe(["-- anyone --", "Regular User"]);
        cut.FindAll("#Owner option").Select(option => option.GetAttribute("value")).ShouldBe(["anyone", "regular-id"]);
        Texts(cut, "#AssignedTo option").ShouldBe(["-- anyone --", "-- unassigned --", "HelpDesk User"]);
        Selected(cut, "#AssignedTo").ShouldBe("unassigned");
        Texts(cut, "#PageSize option").ShouldBe(["10", "20", "30", "50", "100"]);
        Selected(cut, "#PageSize").ShouldBe("20");
        Texts(cut, "#ticketList .pagination li").ShouldBe(["1", "2", "»"]);
        cut.FindAll("#ticketList .pagination li.active").Select(item => item.TextContent).ShouldBe(["1"]);
        cut.Find("#reset-confirm").GetAttribute("style").ShouldBe("display: none;");
        _api.Received(1).GetTicketListAsync("opentickets", 1, Arg.Any<CancellationToken>());
    }

    [Fact]
    [Trait("Item", "P-008")]
    public void Without_a_list_name_the_page_asks_for_the_first_list_and_a_page_by_its_address()
    {
        Render<TicketCenterPage>();
        Render<TicketCenterPage>(parameters => parameters.Add(page => page.ListName, "opentickets").Add(page => page.Page, 2));

        _api.Received(1).GetTicketListAsync(null, 1, Arg.Any<CancellationToken>());
        _api.Received(1).GetTicketListAsync("opentickets", 2, Arg.Any<CancellationToken>());
    }

    [Fact]
    [Trait("Item", "P-008")]
    public void A_list_of_one_project_shows_no_project_and_one_page_the_pager_with_that_page()
    {
        _api.GetTicketListAsync(Arg.Any<string?>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(List(page: 1) with { DisplayProjects = false, PageCount = 1 });

        var cut = Render<TicketCenterPage>(parameters => parameters.Add(page => page.ListName, "opentickets"));

        cut.WaitForAssertion(() => Rows(cut)[0].ShouldStartWith("#4 Fourth MoreInfo ticket|"));
        cut.FindAll("#ticketList .pagination li.active span").Select(item => item.TextContent).ShouldBe(["1"]);
        Texts(cut, "#ticketList .pagination li").ShouldBe(["1"]);
    }

    [Fact]
    [Trait("Item", "P-008")]
    public void A_page_of_the_pager_shows_that_page_in_place()
    {
        _api.GetTicketListAsync("opentickets", 2, Arg.Any<CancellationToken>()).Returns(List(page: 2));
        var navigation = Services.GetRequiredService<NavigationManager>();
        var cut = Render<TicketCenterPage>(parameters => parameters.Add(page => page.ListName, "opentickets"));
        cut.WaitForAssertion(() => Texts(cut, "#ticketList .pagination li").ShouldBe(["1", "2", "»"]));

        cut.FindAll("#ticketList .pagination a").Single(link => link.TextContent == "2").Click();

        cut.WaitForAssertion(() => Texts(cut, "#ticketList .pagination li").ShouldBe(["«", "1", "2"]));
        navigation.Uri.ShouldBe("http://localhost/");
    }

    [Theory]
    [Trait("Item", "P-008")]
    [InlineData(false)]
    [InlineData(true)]
    public void A_click_on_a_header_sorts_by_its_column_and_a_shift_click_adds_it(bool shift)
    {
        _api.SortTicketListAsync(Arg.Any<SortTicketList>(), Arg.Any<CancellationToken>())
            .Returns(List(page: 1) with { SortColumns = [new("Title", false)] });
        var cut = Render<TicketCenterPage>(parameters => parameters.Add(page => page.ListName, "opentickets"));
        cut.WaitForAssertion(() => Texts(cut, "#ticketList thead th").Count.ShouldBe(12));

        cut.FindAll("#ticketList thead th a").Single(link => link.TextContent == "Title").Click(new() { ShiftKey = shift });

        cut.WaitForAssertion(() => Texts(cut, "#ticketList thead th")[1].ShouldBe("Title[1]"));
        _api.Received(1).SortTicketListAsync(new SortTicketList("opentickets", 1, "Title", shift), Arg.Any<CancellationToken>());
    }

    [Theory]
    [Trait("Item", "P-008")]
    [InlineData("#Owner", "regular-id", "Open", "regular-id", "unassigned", 20)]
    [InlineData("#AssignedTo", "anyone", "Open", "anyone", "anyone", 20)]
    [InlineData("#PageSize", "50", "Open", "anyone", "unassigned", 50)]
    [InlineData("#TicketStatus", "Closed", "Closed", "anyone", "unassigned", 20)]
    public void A_changed_filter_posts_the_filter_bar_and_shows_the_answer(string select, string value, string status, string owner, string assigned, int pageSize)
    {
        _api.FilterTicketListAsync(Arg.Any<FilterTicketList>(), Arg.Any<CancellationToken>())
            .Returns(List(page: 1) with { TotalItemCount = 19 });
        var cut = Render<TicketCenterPage>(parameters => parameters.Add(page => page.ListName, "opentickets"));
        cut.WaitForAssertion(() => Texts(cut, "#ticketList #PageSize + label").ShouldBe(["of 36"]));

        cut.Find(select).Change(value);

        cut.WaitForAssertion(() => Texts(cut, "#ticketList #PageSize + label").ShouldBe(["of 19"]));
        _api.Received(1).FilterTicketListAsync(new FilterTicketList("opentickets", pageSize, status, owner, assigned), Arg.Any<CancellationToken>());
    }

    /// <summary>The filter bar posts what its selects show, as the original's form does, also while the answer to an earlier change is on its way.</summary>
    [Fact]
    [Trait("Item", "P-008")]
    public void A_second_change_before_the_first_answer_posts_both_changes()
    {
        var first = new TaskCompletionSource<TicketListDto>();
        _api.FilterTicketListAsync(Arg.Any<FilterTicketList>(), Arg.Any<CancellationToken>()).Returns(first.Task, Task.FromResult(List(page: 1)));
        var cut = Render<TicketCenterPage>(parameters => parameters.Add(page => page.ListName, "opentickets"));
        cut.WaitForAssertion(() => Texts(cut, "#ticketList #PageSize + label").ShouldBe(["of 36"]));

        cut.Find("#Owner").Change("regular-id");
        cut.Find("#AssignedTo").Change("anyone");
        first.SetResult(List(page: 1));

        _api.Received(1).FilterTicketListAsync(new FilterTicketList("opentickets", 20, "Open", "regular-id", "unassigned"), Arg.Any<CancellationToken>());
        _api.Received(1).FilterTicketListAsync(new FilterTicketList("opentickets", 20, "Open", "regular-id", "anyone"), Arg.Any<CancellationToken>());
    }

    /// <summary>An answer that comes after the answer to a later change is not shown: the list shows the last change.</summary>
    [Fact]
    [Trait("Item", "P-008")]
    public void The_answer_to_an_earlier_change_that_comes_last_is_not_shown()
    {
        var first = new TaskCompletionSource<TicketListDto>();
        _api.FilterTicketListAsync(Arg.Any<FilterTicketList>(), Arg.Any<CancellationToken>())
            .Returns(first.Task, Task.FromResult(List(page: 1) with { TotalItemCount = 36 }));
        var cut = Render<TicketCenterPage>(parameters => parameters.Add(page => page.ListName, "opentickets"));
        cut.WaitForAssertion(() => Texts(cut, "#ticketList #PageSize + label").ShouldBe(["of 36"]));

        cut.Find("#Owner").Change("regular-id");
        cut.Find("#AssignedTo").Change("anyone");
        cut.InvokeAsync(() => first.SetResult(List(page: 1) with { TotalItemCount = 1 }));

        Texts(cut, "#ticketList #PageSize + label").ShouldBe(["of 36"]);
    }

    [Fact]
    [Trait("Item", "P-008")]
    public void Reset_lists_asks_first_and_on_yes_resets_and_opens_the_ticket_center()
    {
        var navigation = Services.GetRequiredService<NavigationManager>();
        var cut = Render<TicketCenterPage>(parameters => parameters.Add(page => page.ListName, "opentickets"));
        cut.WaitForAssertion(() => Texts(cut, ".menulist li.small a").Count.ShouldBe(2));

        cut.Find(".menulist a[data-target='#reset-confirm']").Click();

        cut.Find("#reset-confirm").GetAttribute("style").ShouldBe("display: block;");
        Texts(cut, "#reset-confirm .modal-title").ShouldBe(["Are you sure you want to reset?"]);
        Texts(cut, "#reset-confirm .modal-body").ShouldBe(["All lists will be reset, including custom sort and filter settings. This cannot be undone!"]);

        cut.Find("#reset-confirm .modal-footer .btn-default").Click();

        cut.Find("#reset-confirm").GetAttribute("style").ShouldBe("display: none;");
        _api.DidNotReceive().ResetTicketListsAsync(Arg.Any<CancellationToken>());

        cut.Find(".menulist a[data-target='#reset-confirm']").Click();
        cut.Find("#reset-confirm .modal-footer .btn-primary").Click();

        cut.WaitForAssertion(() => navigation.Uri.ShouldBe("http://localhost/tickets"));
        _api.Received(1).ResetTicketListsAsync(Arg.Any<CancellationToken>());
    }

    /// <summary>The values the filter bar's selects post and their classes (<c>FilterBarViewModel.cs:61-185</c>).</summary>
    [Fact]
    [Trait("Item", "P-008")]
    public void The_selects_post_the_originals_values_and_a_disabled_one_says_so_in_its_class()
    {
        var cut = Render<TicketCenterPage>(parameters => parameters.Add(page => page.ListName, "opentickets"));

        cut.WaitForAssertion(() => cut.FindAll("#TicketStatus option").Select(option => option.GetAttribute("value"))
            .ShouldBe(["Any", "Open", "Active", "MoreInfo", "Resolved", "Closed"]));
        cut.FindAll("#AssignedTo option").Select(option => option.GetAttribute("value")).ShouldBe(["anyone", "unassigned", "staff-id"]);
        cut.FindAll("#filterForm select").Select(select => select.ClassName)
            .ShouldBe(["postback disabled form-control", "postback form-control", "postback form-control", "postback form-control number-select"]);
    }

    /// <summary>Each header sorts by its own column (<c>_TicketList.cshtml:33-69</c>).</summary>
    [Theory]
    [Trait("Item", "P-008")]
    [InlineData("ID", "TicketId")]
    [InlineData("Status", "TicketStatus")]
    [InlineData("Owner", "Owner")]
    [InlineData("Assigned", "AssignedTo")]
    [InlineData("Type", "TicketType")]
    [InlineData("Category", "Category")]
    [InlineData("Priority", "Priority")]
    [InlineData("Target", "TargetDate")]
    [InlineData("Due", "DueDate")]
    [InlineData("Created", "CreatedDate")]
    [InlineData("Updated", "LastUpdateDate")]
    public void Each_header_sorts_by_its_column(string header, string column)
    {
        var cut = Render<TicketCenterPage>(parameters => parameters.Add(page => page.ListName, "opentickets"));
        cut.WaitForAssertion(() => Texts(cut, "#ticketList thead th").Count.ShouldBe(12));

        cut.FindAll("#ticketList thead th a").Single(link => link.TextContent == header).Click();

        _api.Received(1).SortTicketListAsync(new SortTicketList("opentickets", 1, column, false), Arg.Any<CancellationToken>());
    }

    [Fact]
    [Trait("Item", "P-008")]
    public void The_filter_button_unfolds_the_filter_bar_and_folds_it_again()
    {
        var cut = Render<TicketCenterPage>(parameters => parameters.Add(page => page.ListName, "opentickets"));
        cut.WaitForAssertion(() => cut.Find("#filterbar-collapse").ClassName.ShouldBe("collapse navbar-collapse "));

        cut.Find("#ticketList .navbar-toggle").Click();
        var unfolded = cut.Find("#filterbar-collapse").ClassName;
        cut.Find("#ticketList .navbar-toggle").Click();

        (unfolded, cut.Find("#filterbar-collapse").ClassName).ShouldBe(("collapse navbar-collapse in", "collapse navbar-collapse "));
    }

    [Fact]
    [Trait("Item", "P-008")]
    public void A_row_neither_due_nor_overdue_is_only_clickable()
    {
        var list = List(page: 1);
        _api.GetTicketListAsync(Arg.Any<string?>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(list with { Tickets = [list.Tickets[1] with { IsOverDue = false }] });

        var cut = Render<TicketCenterPage>(parameters => parameters.Add(page => page.ListName, "opentickets"));

        cut.WaitForAssertion(() => cut.FindAll("#ticketList tbody tr").Select(row => row.ClassName).ShouldBe(["clickable"]));
    }

    [Fact]
    [Trait("Item", "P-008")]
    public void A_click_on_a_row_opens_its_ticket()
    {
        var navigation = Services.GetRequiredService<NavigationManager>();
        var cut = Render<TicketCenterPage>(parameters => parameters.Add(page => page.ListName, "opentickets"));
        cut.WaitForAssertion(() => cut.FindAll("#ticketList tbody tr").Count.ShouldBe(2));

        cut.FindAll("#ticketList tbody tr")[1].Click();

        navigation.Uri.ShouldBe("http://localhost/ticket/5");
    }

    [Fact]
    [Trait("Item", "P-008")]
    public void A_list_the_api_refuses_shows_the_error_page()
    {
        _api.GetTicketListAsync(Arg.Any<string?>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns<TicketListDto>(_ => throw new HttpRequestException("down"));

        Should.Throw<InvalidOperationException>(() => Render<TicketCenterPage>(parameters => parameters.Add(page => page.ListName, "nolist")));
    }

    private static TicketListDto List(int page)
    {
        var today = DateTimeOffset.Now;
        return new TicketListDto(
            "opentickets",
            [new("unassigned", "Unassigned"), new("opentickets", "Open Tickets")],
            [new("TicketStatus", false), new("TargetDate", false), new("LastUpdateDate", true)],
            new TicketListFilterDto(20, "Open", "anyone", "unassigned", TicketStatusDisabled: true, OwnerDisabled: false, AssignedToDisabled: false),
            [
                new(4, "Fourth MoreInfo ticket", "Default", "MoreInfo", "Regular User", "Admin User", "Problem", "Software", "High",
                    new DateTimeOffset(2027, 1, 2, 10, 0, 0, TimeSpan.Zero), new DateTimeOffset(2026, 12, 24, 23, 0, 0, TimeSpan.Zero), today, today, IsDue: true, IsOverDue: false),
                new(5, "Fifth ticket", "Default", "Closed", null, null, "Question", "Hardware", null, null, null, today, today, IsDue: false, IsOverDue: true),
            ],
            page,
            PageCount: 2,
            TotalItemCount: 36,
            DisplayProjects: true,
            [new("regular-id", "Regular User")],
            [new("staff-id", "HelpDesk User")]);
    }

    private static List<string> Texts(IRenderedComponent<TicketCenterPage> cut, string selector) =>
        [.. cut.FindAll(selector).Select(element => Collapse(element.TextContent))];

    private static string Selected(IRenderedComponent<TicketCenterPage> cut, string selector) =>
        cut.FindAll($"{selector} option").Single(option => option.HasAttribute("selected")).GetAttribute("value")!;

    /// <summary>Each row's cells up to the due date, the spaces collapsed, joined by <c>|</c>, as the parity test reads them.</summary>
    private static List<string> Rows(IRenderedComponent<TicketCenterPage> cut) =>
        [.. cut.FindAll("#ticketList tbody tr").Select(row => string.Join('|', row.Children.Take(9).Select(cell => Collapse(cell.TextContent))))];

    private static string Collapse(string text) => string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}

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
