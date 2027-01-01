using System.Text.Json.Nodes;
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

    public Task DisposeAsync() => DemoDatabase.ExecuteAsync(fixture, $"""
        {DemoDatabase.ForgetListSettings}
        DELETE FROM dbo.Tickets WHERE Title = '{s_title}';
        """);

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

    private Task<IPage> OpenListAsync(string list) => new DesignPages(fixture).OpenAsync(new DesignPageRow(list, list, SignIn: true), width: Phone);

    /// <summary>The width of the place the text stands in; none of the text is cut off there.</summary>
    private static async Task<int> WidthAsync(IPage page, string text)
    {
        var place = page.GetByText(text, new() { Exact = true }).First;
        (await place.EvaluateAsync<bool>("place => place.parentElement.scrollWidth <= place.parentElement.clientWidth")).ShouldBeTrue();
        return await place.EvaluateAsync<int>("place => Math.round(place.parentElement.getBoundingClientRect().width)");
    }
}
