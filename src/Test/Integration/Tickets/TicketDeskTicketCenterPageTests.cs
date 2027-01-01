using System.Globalization;
using Bunit;
using Deskizr.Contracts.Tickets;
using Deskizr.Contracts.Users;
using Deskizr.Host.TicketDesk.Client;
using Deskizr.Host.TicketDesk.Client.Layout;
using Deskizr.Host.TicketDesk.Client.Tickets.Pages;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// P-008 and slice 7 of the spec DesignSystem: the ticket center in the application's frame, rendered with bUnit on the client's real
/// registrations (BR-13), only the API clients and the browser faked: the in-process twin of <c>TicketCenterParityTests</c> for what the
/// page does (<c>Views/TicketCenter/</c>, <c>Scripts/ticketdesk/ticketcenter.js</c>).
/// </summary>
public sealed class TicketDeskTicketCenterPageTests : DesignSystemContext
{
    private const string Heading = "main [data-dv=page-header] h1";
    private const string ListLinks = "main [data-ticket-lists] a";
    private const string CurrentList = "main [data-ticket-lists] a[aria-current=page]";
    private const string Headers = "main [data-ticket-list] thead th button";
    private const string RowActivators = "main [data-ticket-list] tbody [data-dv-part=row-activator]";
    private const string EmptyState = "main [data-dv=empty-state] [data-dv-part=title]";
    private const string Total = "main [data-ticket-total]";
    private const string PagerItems = "main nav[data-pager] li";
    private const string FilterButton = "main [data-filter-toggle]";
    private const string ResetButton = "main [data-reset-lists]";
    private const string Dialog = "[role=dialog]";

    private readonly ITicketsApi _api = Substitute.For<ITicketsApi>();

    public TicketDeskTicketCenterPageTests()
    {
        // The original's dates in the culture of its demo, US English.
        UseCulture("en-US");
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        Services.AddFakeAuthApi().SignedIn(new CurrentUserDto("staff@example.com", "HelpDesk User", [TicketDeskRoles.HelpDeskUsers]));
        AddFakeSetupApi(ReadyDatabase);
        AddFakeProjectMenuApi();
        Services.RemoveAll<ITicketsApi>();
        Services.AddSingleton(_api);
        JSInterop.Mode = JSRuntimeMode.Loose;
        Answers(List(page: 1));
    }

    [Fact]
    [Trait("Item", "P-008")]
    [Trait("AC", "AC-11")]
    public void The_page_shows_the_menu_the_sorted_headers_the_rows_the_filters_and_the_pager()
    {
        var cut = RenderPage("opentickets");

        cut.WaitForAssertion(() => Links(cut, ListLinks).ShouldBe(["Unassigned /tickets/unassigned", "Open Tickets /tickets/opentickets"]));
        Texts(cut, Heading).ShouldBe(["Ticket Center"]);
        Texts(cut, CurrentList).ShouldBe(["Open Tickets"]);
        Texts(cut, Headers).ShouldBe(
            ["ID", "Title", "Status[1]", "Owner", "Assigned", "Type", "Category", "Priority", "Target[2]", "Due", "Created", "Updated[3]"]);
        Names(cut, Headers + " [role=img][aria-label]").ShouldBe(["Ascending", "Ascending", "Descending"]);
        cut.FindAll(Headers).Select(button => button.GetAttribute("title")).Distinct()
            .ShouldBe(["[shift+click] to add or remove columns from the sort"]);
        Rows(cut).ShouldBe([
            "#4 Fourth MoreInfo ticket Due Default|More Info|Regular User|Admin User|Problem|Software|High|1/2/2027|12/24/2026",
            "#5 Fifth ticket Overdue Default|Closed|||Question|Hardware|||",
        ]);
        cut.FindAll("main [data-ticket-list] tbody a").Select(link => link.GetAttribute("href")).ShouldBe(["/ticket/4", "/ticket/5"]);
        Texts(cut, Total).ShouldBe(["of 36"]);
        Texts(cut, PagerItems).ShouldBe(["1", "2", "»"]);
        Texts(cut, PagerItems + " [aria-current=page]").ShouldBe(["1"]);
        cut.FindAll(EmptyState).ShouldBeEmpty();
        cut.FindAll(Dialog).ShouldBeEmpty();
        _api.Received(1).GetTicketListAsync("opentickets", 1, Arg.Any<CancellationToken>());
    }

    [Fact]
    [Trait("Item", "P-008")]
    [Trait("AC", "AC-11")]
    public void The_filters_show_the_lists_choices_and_a_fixed_one_is_disabled()
    {
        var cut = RenderPage("opentickets");

        cut.WaitForAssertion(() => Shown(cut, "#TicketStatus").ShouldBe("-- open --"));
        (Shown(cut, "#Owner"), Shown(cut, "#AssignedTo"), Shown(cut, "#PageSize")).ShouldBe(("-- anyone --", "-- unassigned --", "20"));
        cut.FindAll("main [role=combobox]").Where(select => select.HasAttribute("disabled")).Select(select => select.Id).ShouldBe(["TicketStatus"]);
        Options(cut, "#Owner").ShouldBe(["-- anyone --", "Regular User"]);
        Options(cut, "#AssignedTo").ShouldBe(["-- anyone --", "-- unassigned --", "HelpDesk User"]);
        Options(cut, "#PageSize").ShouldBe(["10", "20", "30", "50", "100"]);
    }

    [Theory]
    [Trait("Item", "P-008")]
    [Trait("AC", "AC-11")]
    [InlineData(null, null, 1)]
    [InlineData("opentickets", 2, 2)]
    public void Without_a_list_name_the_page_asks_for_the_first_list_and_a_page_by_its_address(string? listName, int? page, int asked)
    {
        var cut = RenderPage(listName, page);

        cut.WaitForAssertion(() => _api.Received(1).GetTicketListAsync(listName, asked, Arg.Any<CancellationToken>()));
    }

    [Fact]
    [Trait("Item", "P-008")]
    [Trait("AC", "AC-11")]
    public void A_list_of_one_project_shows_no_project_and_one_page_the_pager_with_that_page()
    {
        Answers(List(page: 1) with { DisplayProjects = false, PageCount = 1 });

        var cut = RenderPage("opentickets");

        cut.WaitForAssertion(() => Rows(cut)[0].ShouldStartWith("#4 Fourth MoreInfo ticket Due|"));
        Texts(cut, PagerItems).ShouldBe(["1"]);
        Texts(cut, PagerItems + " [aria-current=page]").ShouldBe(["1"]);
    }

    [Theory]
    [Trait("Item", "P-008")]
    [Trait("AC", "AC-11")]
    [InlineData("2")]
    [InlineData("»")]
    public void A_page_of_the_pager_shows_that_page_in_place(string item)
    {
        _api.GetTicketListAsync("opentickets", 2, Arg.Any<CancellationToken>()).Returns(List(page: 2));
        var navigation = Services.GetRequiredService<NavigationManager>();
        var cut = RenderPage("opentickets");
        cut.WaitForAssertion(() => Texts(cut, PagerItems).ShouldBe(["1", "2", "»"]));

        Button(cut, PagerItems + " button", item).Click();

        cut.WaitForAssertion(() => Texts(cut, PagerItems).ShouldBe(["«", "1", "2"]));
        navigation.Uri.ShouldBe("http://localhost/");
    }

    /// <summary>The current page is a button that stays where the focus is; it asks for nothing.</summary>
    [Fact]
    [Trait("AC", "AC-11")]
    public void The_current_page_of_the_pager_sends_nothing()
    {
        var cut = RenderPage("opentickets");
        cut.WaitForAssertion(() => Texts(cut, PagerItems).ShouldBe(["1", "2", "»"]));

        Button(cut, PagerItems + " button", "1").Click();

        _api.ReceivedCalls().Count().ShouldBe(1);
    }

    [Theory]
    [Trait("Item", "P-008")]
    [Trait("AC", "AC-11")]
    [InlineData(false)]
    [InlineData(true)]
    public void A_click_on_a_header_sorts_by_its_column_and_a_shift_click_adds_it(bool shift)
    {
        _api.SortTicketListAsync(Arg.Any<SortTicketList>(), Arg.Any<CancellationToken>())
            .Returns(List(page: 1) with { SortColumns = [new("Title", false)] });
        var cut = RenderPage("opentickets");
        cut.WaitForAssertion(() => cut.FindAll(Headers).Count.ShouldBe(12));

        Button(cut, Headers, "Title").Click(new() { ShiftKey = shift });

        cut.WaitForAssertion(() => Texts(cut, Headers)[1].ShouldBe("Title[1]"));
        _api.Received(1).SortTicketListAsync(new SortTicketList("opentickets", 1, "Title", shift), Arg.Any<CancellationToken>());
    }

    /// <summary>Each choice of each filter is sent as the value the original posts (<c>FilterBarViewModel.cs:61-185</c>), the others as shown.</summary>
    [Theory]
    [Trait("Item", "P-008")]
    [Trait("AC", "AC-11")]
    [InlineData("#Owner", "Regular User", "Open", "regular-id", "unassigned", 20)]
    [InlineData("#AssignedTo", "-- anyone --", "Open", "anyone", "anyone", 20)]
    [InlineData("#AssignedTo", "HelpDesk User", "Open", "anyone", "staff-id", 20)]
    [InlineData("#PageSize", "50", "Open", "anyone", "unassigned", 50)]
    [InlineData("#TicketStatus", "-- any --", "Any", "anyone", "unassigned", 20)]
    [InlineData("#TicketStatus", "Active", "Active", "anyone", "unassigned", 20)]
    [InlineData("#TicketStatus", "More Info", "MoreInfo", "anyone", "unassigned", 20)]
    [InlineData("#TicketStatus", "Resolved", "Resolved", "anyone", "unassigned", 20)]
    [InlineData("#TicketStatus", "Closed", "Closed", "anyone", "unassigned", 20)]
    public void A_changed_filter_posts_the_filter_bar_and_shows_the_answer(string select, string choice, string status, string owner, string assigned, int pageSize)
    {
        var list = List(page: 1);
        Answers(list with { Filter = list.Filter with { TicketStatusDisabled = false } });
        _api.FilterTicketListAsync(Arg.Any<FilterTicketList>(), Arg.Any<CancellationToken>()).Returns(list with { TotalItemCount = 19 });
        var cut = RenderPage("opentickets");
        cut.WaitForAssertion(() => Texts(cut, Total).ShouldBe(["of 36"]));

        Choose(cut, select, choice);

        cut.WaitForAssertion(() => Texts(cut, Total).ShouldBe(["of 19"]));
        _api.Received(1).FilterTicketListAsync(new FilterTicketList("opentickets", pageSize, status, owner, assigned), Arg.Any<CancellationToken>());
    }

    /// <summary>The filter bar posts what its selects show, as the original's form does, also while the answer to an earlier change is on its way.</summary>
    [Fact]
    [Trait("Item", "P-008")]
    [Trait("AC", "AC-11")]
    public void A_second_change_before_the_first_answer_posts_both_changes()
    {
        var first = new TaskCompletionSource<TicketListDto>();
        _api.FilterTicketListAsync(Arg.Any<FilterTicketList>(), Arg.Any<CancellationToken>()).Returns(first.Task, Task.FromResult(List(page: 1)));
        var cut = RenderPage("opentickets");
        cut.WaitForAssertion(() => Texts(cut, Total).ShouldBe(["of 36"]));

        Choose(cut, "#Owner", "Regular User");
        Choose(cut, "#AssignedTo", "-- anyone --");
        first.SetResult(List(page: 1));

        _api.Received(1).FilterTicketListAsync(new FilterTicketList("opentickets", 20, "Open", "regular-id", "unassigned"), Arg.Any<CancellationToken>());
        _api.Received(1).FilterTicketListAsync(new FilterTicketList("opentickets", 20, "Open", "regular-id", "anyone"), Arg.Any<CancellationToken>());
    }

    /// <summary>An answer that comes after the answer to a later change is not shown: the list shows the last change.</summary>
    [Fact]
    [Trait("Item", "P-008")]
    [Trait("AC", "AC-11")]
    public void The_answer_to_an_earlier_change_that_comes_last_is_not_shown()
    {
        var first = new TaskCompletionSource<TicketListDto>();
        _api.FilterTicketListAsync(Arg.Any<FilterTicketList>(), Arg.Any<CancellationToken>())
            .Returns(first.Task, Task.FromResult(List(page: 1) with { TotalItemCount = 35 }));
        var cut = RenderPage("opentickets");
        cut.WaitForAssertion(() => Texts(cut, Total).ShouldBe(["of 36"]));

        Choose(cut, "#Owner", "Regular User");
        Choose(cut, "#AssignedTo", "-- anyone --");
        cut.WaitForAssertion(() => Texts(cut, Total).ShouldBe(["of 35"]));
        cut.InvokeAsync(() => first.SetResult(List(page: 1) with { TotalItemCount = 1 }));

        Texts(cut, Total).ShouldBe(["of 35"]);
    }

    [Fact]
    [Trait("Item", "P-008")]
    [Trait("AC", "AC-11")]
    public void Reset_lists_asks_first_and_on_yes_resets_and_opens_the_ticket_center()
    {
        var navigation = Services.GetRequiredService<NavigationManager>();
        var cut = OpenReset();

        Texts(cut, Dialog + " [data-reset-title]").ShouldBe(["Are you sure you want to reset?"]);
        Texts(cut, Dialog + " [data-reset-warning]").ShouldBe(["All lists will be reset, including custom sort and filter settings. This cannot be undone!"]);
        _api.DidNotReceive().ResetTicketListsAsync(Arg.Any<CancellationToken>());

        Button(cut, Dialog + " button", "Reset Lists").Click();

        cut.WaitForAssertion(() => navigation.Uri.ShouldBe("http://localhost/tickets"));
        _api.Received(1).ResetTicketListsAsync(Arg.Any<CancellationToken>());
        cut.WaitForAssertion(() => cut.FindAll(Dialog).ShouldBeEmpty());
    }

    [Fact]
    [Trait("Item", "P-008")]
    [Trait("AC", "AC-35")]
    public void Cancel_ends_the_question_and_resets_nothing()
    {
        var cut = OpenReset();

        Button(cut, Dialog + " button", "Cancel").Click();

        cut.WaitForAssertion(() => cut.FindAll(Dialog).ShouldBeEmpty());
        _api.DidNotReceive().ResetTicketListsAsync(Arg.Any<CancellationToken>());
    }

    /// <summary>The dialog stands outside the page, its failure is the page's all the same.</summary>
    [Fact]
    [Trait("AC", "AC-11")]
    public void A_reset_the_api_refuses_shows_the_error_page()
    {
        _api.ResetTicketListsAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException("down"));
        var cut = OpenReset();

        Button(cut, Dialog + " button", "Reset Lists").Click();

        cut.WaitForAssertion(() => Texts(cut, Heading).ShouldBe(["Error."]));
    }

    /// <summary>Each header sorts by its own column (<c>_TicketList.cshtml:33-69</c>).</summary>
    [Theory]
    [Trait("Item", "P-008")]
    [Trait("AC", "AC-11")]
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
        Answers(List(page: 1) with { SortColumns = [] });
        var cut = RenderPage("opentickets");
        cut.WaitForAssertion(() => cut.FindAll(Headers).Count.ShouldBe(12));

        Button(cut, Headers, header).Click();

        _api.Received(1).SortTicketListAsync(new SortTicketList("opentickets", 1, column, false), Arg.Any<CancellationToken>());
    }

    /// <summary>On a narrow screen the filters fold behind the button, which says whether they are shown.</summary>
    [Fact]
    [Trait("Item", "P-008")]
    [Trait("AC", "AC-11")]
    public void The_filter_button_unfolds_the_filter_bar_and_folds_it_again()
    {
        var cut = RenderPage("opentickets");
        cut.WaitForAssertion(() => Expanded(cut).ShouldBe(["false"]));

        cut.Find(FilterButton).Click();
        var unfolded = Expanded(cut);
        cut.Find(FilterButton).Click();

        unfolded.ShouldBe(["true"]);
        Expanded(cut).ShouldBe(["false"]);
    }

    /// <summary>LD-3 (DEV-57): what the original tells by a row's colour alone has a word, in the three languages.</summary>
    [Theory]
    [Trait("AC", "AC-12")]
    [Trait("Deviation", "DEV-57")]
    [InlineData("en-US", "Due", "Overdue")]
    [InlineData("de-DE", "Fällig", "Überfällig")]
    [InlineData("pt-BR", "Vence hoje", "Atrasado")]
    public void A_due_ticket_and_an_overdue_one_say_so_and_any_other_neither(string culture, string due, string overdue)
    {
        UseCulture(culture);
        var list = List(page: 1);
        Answers(list with { Tickets = [.. list.Tickets, list.Tickets[1] with { TicketId = 6, IsOverDue = false }] });

        var cut = RenderPage("opentickets");

        cut.WaitForAssertion(() => cut.FindAll(RowActivators).Count.ShouldBe(3));
        cut.FindAll("main [data-ticket-list] tbody tr").Select(row => string.Join('|', row.QuerySelectorAll("[data-due]").Select(word => Collapse(word.TextContent))))
            .ShouldBe([due, overdue, ""]);
    }

    /// <summary>LD-5 (DEV-59): a list without tickets says so, and has no pager.</summary>
    [Fact]
    [Trait("AC", "AC-13")]
    [Trait("Deviation", "DEV-59")]
    public void A_list_without_tickets_shows_the_empty_state()
    {
        Answers(Empty());

        var cut = RenderPage("opentickets");

        cut.WaitForAssertion(() => Texts(cut, EmptyState).ShouldBe(["No tickets in this list"]));
        cut.FindAll(PagerItems).ShouldBeEmpty();
        Texts(cut, Total).ShouldBe(["of 0"]);
    }

    /// <summary>Until the answer is there nobody knows whether the list is empty.</summary>
    [Fact]
    [Trait("AC", "AC-13")]
    public void While_the_first_list_loads_there_is_no_empty_state()
    {
        var answer = new TaskCompletionSource<TicketListDto>();
        _api.GetTicketListAsync(Arg.Any<string?>(), Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(answer.Task);

        var cut = RenderPage("opentickets");

        cut.WaitForAssertion(() => Texts(cut, Heading).ShouldBe(["Ticket Center"]));
        cut.FindAll(EmptyState).ShouldBeEmpty();
        cut.InvokeAsync(() => answer.SetResult(Empty()));
        cut.WaitForAssertion(() => cut.FindAll(EmptyState).Count.ShouldBe(1));
    }

    /// <summary>The same for a list asked for while an empty one is shown.</summary>
    [Fact]
    [Trait("AC", "AC-13")]
    public void While_a_list_loads_after_an_empty_one_there_is_no_empty_state()
    {
        var answer = new TaskCompletionSource<TicketListDto>();
        Answers(Empty());
        _api.SortTicketListAsync(Arg.Any<SortTicketList>(), Arg.Any<CancellationToken>()).Returns(answer.Task);
        var cut = RenderPage("opentickets");
        cut.WaitForAssertion(() => cut.FindAll(EmptyState).Count.ShouldBe(1));

        Button(cut, Headers, "Title").Click();

        cut.FindAll(EmptyState).ShouldBeEmpty();
        cut.InvokeAsync(() => answer.SetResult(Empty()));
        cut.WaitForAssertion(() => cut.FindAll(EmptyState).Count.ShouldBe(1));
    }

    /// <summary>BR-12: what the design system's parts and MudBlazor's show or read out on the page is in the chosen language.</summary>
    [Theory]
    [Trait("AC", "AC-6")]
    [InlineData("de-DE", "Filter", "Ticket öffnen", "Seiten", "Erste Seite|Vorherige Seite|Nächste Seite|Letzte Seite", "Seite 8", "Aufsteigend|Aufsteigend|Absteigend", "Keine Tickets in dieser Liste")]
    [InlineData("pt-BR", "Filtros", "Abrir chamado", "Páginas", "Primeira página|Página anterior|Próxima página|Última página", "Página 8", "Crescente|Crescente|Decrescente", "Nenhum chamado nesta lista")]
    public void The_parts_speak_the_chosen_language(
        string culture, string filters, string open, string pages, string arrows, string current, string directions, string empty)
    {
        UseCulture(culture);
        Answers(List(page: 8) with { PageCount = 20 });
        _api.SortTicketListAsync(Arg.Any<SortTicketList>(), Arg.Any<CancellationToken>()).Returns(Empty());
        var cut = RenderPage("opentickets");
        cut.WaitForAssertion(() => cut.FindAll(FilterButton).Count.ShouldBe(1));

        Texts(cut, FilterButton).ShouldBe([filters]);
        Names(cut, RowActivators).Distinct().ShouldBe([open]);
        Names(cut, "main nav[data-pager]").ShouldBe([pages]);
        cut.FindAll(PagerItems + " button").Where(button => button.TextContent.Trim()[0] is '«' or '»').Select(button => button.GetAttribute("aria-label"))
            .ShouldBe(arrows.Split('|'));
        Names(cut, PagerItems + " [aria-current=page]").ShouldBe([current]);
        Names(cut, Headers + " [role=img][aria-label]").ShouldBe(directions.Split('|'));

        cut.FindAll(Headers)[0].Click();

        cut.WaitForAssertion(() => Texts(cut, EmptyState).ShouldBe([empty]));
    }

    [Fact]
    [Trait("Item", "P-008")]
    [Trait("AC", "AC-11")]
    public void A_click_on_a_row_opens_its_ticket()
    {
        var navigation = Services.GetRequiredService<NavigationManager>();
        var cut = RenderPage("opentickets");
        cut.WaitForAssertion(() => cut.FindAll(RowActivators).Count.ShouldBe(2));

        cut.FindAll(RowActivators)[1].Click();

        navigation.Uri.ShouldBe("http://localhost/ticket/5");
    }

    [Fact]
    [Trait("Item", "P-008")]
    [Trait("AC", "AC-11")]
    public void A_list_the_api_refuses_shows_the_error_page()
    {
        _api.GetTicketListAsync(Arg.Any<string?>(), Arg.Any<int>(), Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException("down"));

        var cut = RenderPage("nolist");

        cut.WaitForAssertion(() => Texts(cut, Heading).ShouldBe(["Error."]));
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

    private static TicketListDto Empty() => List(page: 1) with { Tickets = [], PageCount = 0, TotalItemCount = 0 };

    private static void UseCulture(string culture)
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
    }

    private void Answers(TicketListDto list) =>
        _api.GetTicketListAsync(Arg.Any<string?>(), Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(list);

    private IRenderedComponent<AppFrame> RenderPage(string? listName, int? page = null) =>
        RenderInLayout(builder =>
        {
            builder.OpenComponent<TicketCenterPage>(0);
            builder.AddAttribute(1, nameof(TicketCenterPage.ListName), listName);
            builder.AddAttribute(2, nameof(TicketCenterPage.Page), page);
            builder.CloseComponent();
        });

    /// <summary>The page with the reset's question open.</summary>
    private IRenderedComponent<AppFrame> OpenReset()
    {
        var cut = RenderPage("opentickets");
        cut.WaitForAssertion(() => cut.FindAll(ResetButton).Count.ShouldBe(1));
        cut.Find(ResetButton).Click();
        cut.WaitForAssertion(() => cut.FindAll(Dialog).Count.ShouldBe(1));
        return cut;
    }

    /// <summary>The choices of a filter, which stand in the page while it is open.</summary>
    private static List<string> Options(IRenderedComponent<AppFrame> cut, string select)
    {
        cut.Find(select).MouseDown();
        var list = cut.Find(select).GetAttribute("aria-controls");
        return Texts(cut, $"#{list} [role=option]");
    }

    private static void Choose(IRenderedComponent<AppFrame> cut, string select, string choice)
    {
        var index = Options(cut, select).IndexOf(choice);
        cut.FindAll($"#{cut.Find(select).GetAttribute("aria-controls")} [role=option]")[index].Click();
    }

    private static string? Shown(IRenderedComponent<AppFrame> cut, string select) =>
        cut.FindAll("main " + select).ShouldHaveSingleItem().GetAttribute("value");

    private static List<string?> Expanded(IRenderedComponent<AppFrame> cut) =>
        [.. cut.FindAll(FilterButton).Select(button => button.GetAttribute("aria-expanded"))];

    private static AngleSharp.Dom.IElement Button(IRenderedComponent<AppFrame> cut, string selector, string text) =>
        cut.FindAll(selector).Single(button => Collapse(button.TextContent) == text || Collapse(button.TextContent).StartsWith(text + "[", StringComparison.Ordinal));

    private static List<string> Texts(IRenderedComponent<AppFrame> cut, string selector) =>
        [.. cut.FindAll(selector).Select(element => Collapse(element.TextContent))];

    private static List<string?> Names(IRenderedComponent<AppFrame> cut, string selector) =>
        [.. cut.FindAll(selector).Select(element => element.GetAttribute("aria-label"))];

    /// <summary>Each row's cells up to the due date, the spaces collapsed, joined by <c>|</c>, the number and the title as one, as the parity test reads them.</summary>
    private static List<string> Rows(IRenderedComponent<AppFrame> cut) =>
        [.. cut.FindAll("main [data-ticket-list] tbody tr").Select(row => row.Children.Take(10).Select(cell => Collapse(cell.TextContent)).ToArray())
            .Select(cells => string.Join('|', [$"{cells[0]} {cells[1]}", .. cells[2..]]))];

    private static string Collapse(string text) => string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
