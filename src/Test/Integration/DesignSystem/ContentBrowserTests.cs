using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Deskizr.Test.Integration.Parity;
using Microsoft.Playwright;
using Shouldly;

namespace Deskizr.Test.Integration.DesignSystem;

/// <summary>
/// Spec DesignSystem: what a page does with the content it is given, on a phone 390 pixels wide, on Deskizr only (DEV-55). The ticket with
/// the longest title is made in the set-up and taken away in the clean-up.
/// </summary>
[Collection(ParityGroup.Name)]
public sealed class ContentBrowserTests(ParityFixture fixture) : IAsyncLifetime
{
    private const int Phone = 390;

    private static readonly string s_title = new('W', 500);
    private static readonly string s_name = new('M', 100);

    public Task InitializeAsync() => DemoDatabase.ExecuteAsync(fixture, $"""
        {DemoDatabase.ForgetListSettings}
        INSERT INTO dbo.Tickets (TicketType, Category, Title, Details, IsHtml, TagList, CreatedBy, CreatedDate, [Owner], AssignedTo, TicketStatus,
            CurrentStatusDate, CurrentStatusSetBy, LastUpdateBy, LastUpdateDate, [Priority], AffectsCustomer, ProjectId)
        SELECT TicketType, Category, '{s_title}', Details, IsHtml, TagList, CreatedBy, CreatedDate, [Owner], AssignedTo, TicketStatus,
            CurrentStatusDate, CurrentStatusSetBy, LastUpdateBy, LastUpdateDate, [Priority], AffectsCustomer, ProjectId
        FROM dbo.Tickets WHERE TicketId = 1;
        """);

    public async Task DisposeAsync()
    {
        await fixture.ClosePagesAsync();
        await DemoDatabase.ExecuteAsync(fixture, $"""
            {DemoDatabase.ForgetListSettings}
            DELETE FROM dbo.Tickets WHERE Title = '{s_title}';
            """);
    }

    /// <summary>
    /// The title comes from the database. The names of the assigned user and of the project, 100 characters each, are put into the API's
    /// answer on its way: the API keeps the users' names for 15 minutes, so a changed one would show too late and stay too long.
    /// </summary>
    [Fact]
    [Trait("AC", "AC-38")]
    public async Task The_longest_title_and_names_do_not_widen_a_list_and_stand_there_whole()
    {
        var page = await OpenListAsync("/tickets/unassigned");
        await page.RouteAsync("**/api/tickets/list*", async route =>
        {
            var answer = await route.FetchAsync();
            var list = JsonNode.Parse(await answer.TextAsync())!; // the list's answer is an object
            var ticket = list["tickets"]!.AsArray().Single(row => (string?)row!["title"] == s_title)!;
            ticket["assignedToName"] = s_name;
            ticket["projectName"] = s_name;
            await route.FulfillAsync(new() { Response = answer, Body = list.ToJsonString() });
        });

        await page.ReloadAsync();

        await Assertions.Expect(page.GetByText(s_name, new() { Exact = true })).ToHaveCountAsync(2);
        (await DesignPages.ReadAsync(page)).DocumentWidth.ShouldBeLessThanOrEqualTo(Phone);
        (await WidthAsync(page, s_title)).ShouldBeInRange(100, Phone);
        (await WidthAsync(page, s_name)).ShouldBeInRange(50, Phone);
    }

    /// <summary>A phone shows the columns whose values it shows on the original; the filters fold behind their button.</summary>
    [Fact]
    [Trait("AC", "AC-11")]
    public async Task On_a_phone_a_list_keeps_its_main_columns_and_folds_its_filters()
    {
        var page = await OpenListAsync("/tickets/opentickets");
        var filter = page.Locator(fixture.Selectors.TicketListOwnerFilter);

        await Assertions.Expect(page.Locator(fixture.Selectors.TicketListHeaders).Filter(new() { Visible = true }))
            .ToHaveTextAsync(["ID", "Title", "Status[1]", "Assigned", "Updated[4]"]);
        await Assertions.Expect(filter).ToBeHiddenAsync();

        await page.Locator("main [data-filter-toggle]").ClickAsync();

        await Assertions.Expect(filter).ToBeVisibleAsync();
    }

    /// <summary>
    /// The ticket with the longest title; the tag, the names, the project and the file, as long as they may be, are put into the API's answer
    /// on its way. Each stands there whole, and on a phone the panel with the dates and the subscribers stands below the details (DEV-58).
    /// </summary>
    [Fact]
    [Trait("AC", "AC-14")]
    [Trait("AC", "AC-38")]
    public async Task The_longest_texts_do_not_widen_a_ticket_and_its_panel_stands_below_the_details()
    {
        var page = await OpenListAsync("/tickets/unassigned");
        await page.RouteAsync(new Regex("/api/ticket/\\d+$"), async route =>
        {
            var answer = await route.FetchAsync();
            var ticket = JsonNode.Parse(await answer.TextAsync())!; // the ticket's answer is an object
            ticket["ownerName"] = s_name;
            ticket["projectName"] = s_name;
            ticket["tags"] = new JsonArray(s_name);
            ticket["subscribers"] = new JsonArray(s_name);
            ticket["files"] = new JsonArray(s_name);
            ticket["events"]!.AsArray().Add(new JsonObject { ["eventByName"] = s_name, ["eventDescription"] = "commented", ["eventDate"] = "2026-12-24T09:30:00+00:00", ["commentHtml"] = $"<p>{s_title}</p>" });
            await route.FulfillAsync(new() { Response = answer, Body = ticket.ToJsonString() });
        });

        await page.Locator(fixture.Selectors.TicketListRows).Filter(new() { HasText = s_title }).Locator("a").ClickAsync();

        await Assertions.Expect(page.Locator("main h1")).ToHaveTextAsync(s_title);
        (await DesignPages.ReadAsync(page)).DocumentWidth.ShouldBeLessThanOrEqualTo(Phone);
        (await CutOffAsync(page)).ShouldBeEmpty();
        var details = await page.Locator(fixture.Selectors.TicketDetailsText).BoundingBoxAsync();
        var panel = await page.Locator("main [data-ticket-panel]").BoundingBoxAsync();
        panel!.Y.ShouldBeGreaterThanOrEqualTo(details!.Y + details.Height); // both are shown: no box would fail here
        await Assertions.Expect(page.Locator(fixture.Selectors.TicketSidebarValues).Last).ToHaveTextAsync(s_name);
    }

    /// <summary>The first ticket found gets the longest texts in the API's answer on its way: the index does not know a ticket put into the database.</summary>
    [Fact]
    [Trait("AC", "AC-38")]
    public async Task The_longest_texts_do_not_widen_the_results_of_a_search_and_stand_there_whole()
    {
        var page = await OpenListAsync("/tickets/unassigned");
        await page.RouteAsync(new Regex("/api/search\\?"), async route =>
        {
            var answer = await route.FetchAsync();
            var results = JsonNode.Parse(await answer.TextAsync())!; // the search's answer is an object
            var ticket = results["tickets"]![0]!; // every demo ticket has the word searched for in its title
            ticket["title"] = s_title;
            ticket["projectName"] = s_name;
            ticket["tags"] = new JsonArray(s_name);
            ticket["assignedToName"] = s_name;
            ticket["ownerName"] = s_name;
            ticket["detailsText"] = s_name;
            await route.FulfillAsync(new() { Response = answer, Body = results.ToJsonString() });
        });

        await page.GotoAsync("search/ticket");

        await Assertions.Expect(page.Locator(fixture.Selectors.SearchResultLinks).First).ToHaveTextAsync(s_title);
        (await DesignPages.ReadAsync(page)).DocumentWidth.ShouldBeLessThanOrEqualTo(Phone);
        (await CutOffAsync(page, fixture.Selectors.SearchResults)).ShouldBeEmpty();
    }

    /// <summary>
    /// A new ticket with the longest tag: it stands there whole. Dragged onto the first tag, it is sent in that place; the request is answered
    /// here, so no ticket is made.
    /// </summary>
    [Fact]
    [Trait("AC", "AC-17")]
    [Trait("AC", "AC-38")]
    public async Task A_dragged_tag_is_sent_in_its_new_place_and_the_longest_does_not_widen_the_form()
    {
        var page = await OpenListAsync("/ticket/new");
        await Assertions.Expect(page.Locator(fixture.Selectors.NewTicketHtmlEditor)).ToBeVisibleAsync();
        await page.RouteAsync("**/api/ticket/new", route => route.Request.Method == "POST" ? route.FulfillAsync(new() { Status = 500 }) : route.ContinueAsync());
        await fixture.ChooseAsync(page, fixture.Selectors.NewTicketProject, "Default");
        await page.Locator(fixture.Selectors.NewTicketTitle).FillAsync("Dragged tags");
        await fixture.ChooseAsync(page, fixture.Selectors.NewTicketType, "Problem");
        await fixture.ChooseAsync(page, fixture.Selectors.NewTicketCategory, "Hardware");
        await page.Locator(fixture.Selectors.NewTicketHtmlEditor).PressSequentiallyAsync("It smokes");
        var tags = page.Locator(fixture.Selectors.NewTicketTags);
        await page.Locator(fixture.Selectors.NewTicketTagInput).PressSequentiallyAsync($"{s_name},");
        await Assertions.Expect(tags).ToHaveTextAsync([s_name]);
        (await DesignPages.ReadAsync(page)).DocumentWidth.ShouldBeLessThanOrEqualTo(Phone);
        (await CutOffAsync(page, "main form")).ShouldBeEmpty();
        await page.Locator($"{fixture.Selectors.NewTicketTags} button").ClickAsync();
        await page.Locator(fixture.Selectors.NewTicketTagInput).PressSequentiallyAsync("printer,fire,smoke,");

        await tags.Nth(2).DragToAsync(tags.Nth(0));

        await Assertions.Expect(tags).ToHaveTextAsync(["smoke", "printer", "fire"]);
        var sent = await page.RunAndWaitForRequestAsync(
            () => page.Locator(fixture.Selectors.NewTicketSubmit).ClickAsync(),
            request => request.Method == "POST" && request.Url.EndsWith("/api/ticket/new", StringComparison.Ordinal));
        JsonNode.Parse(sent.PostData!)!["tagList"]!.GetValue<string>().ShouldBe("smoke,printer,fire"); // the request just waited for has a body
    }

    /// <summary>The long texts under <paramref name="root"/> that do not stand whole inside the window, by the element that holds them.</summary>
    private static Task<string[]> CutOffAsync(IPage page, string root = "main [data-ticket]") => page.EvaluateAsync<string[]>("""
        root => [...document.querySelectorAll(`${root} *`)]
            .filter(element => [...element.childNodes].some(node => node.nodeType === Node.TEXT_NODE && /[WM]{100}/.test(node.data)))
            .filter(element => {
                const text = document.createRange();
                text.selectNodeContents(element);
                const box = text.getBoundingClientRect();
                return box.width === 0 || box.left < 0 || box.right > window.innerWidth || element.scrollWidth > element.clientWidth && element.clientWidth > 0;
            })
            .map(element => element.outerHTML.slice(0, 80))
        """, root);

    private Task<IPage> OpenListAsync(string list) => new DesignPages(fixture).OpenAsync(new DesignPageRow(list, list, SignIn: true), width: Phone);

    /// <summary>The width of the place the text stands in; none of the text is cut off there.</summary>
    private static async Task<int> WidthAsync(IPage page, string text)
    {
        var place = page.GetByText(text, new() { Exact = true }).First;
        (await place.EvaluateAsync<bool>("place => place.parentElement.scrollWidth <= place.parentElement.clientWidth")).ShouldBeTrue();
        return await place.EvaluateAsync<int>("place => Math.round(place.parentElement.getBoundingClientRect().width)");
    }
}
