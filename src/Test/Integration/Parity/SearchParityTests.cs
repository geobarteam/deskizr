using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.Playwright;
using Shouldly;

namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// Roadmap item P-016: the search. Original: <c>TicketDesk.Web.Client/Controllers/SearchController.cs</c> (<c>/search</c> and
/// <c>/search/{term}</c>, the selected project's filter, the project line when more than one project exists),
/// <c>Views/Search/Index.cshtml</c>, <c>Views/Shared/_QuickSearch.cshtml</c> (a GET of the term to <c>/search</c>),
/// <c>App_Start/Startup.Search.cs</c> (a saved ticket queued for the index) and <c>TicketDesk.Search.Lucene/</c> (its fields and query
/// parsing, at most 20 results). The original's demo data leaves its index empty, the port rebuilds its index from the database at start
/// (DEV-12): so a test searches only for a word a ticket was given by a save during the test, which both index after the save (DEV-13).
/// Each test puts the tickets, their events, their subscribers and the user settings back as it found them, the same SQL on both.
/// </summary>
[Collection(ParityGroup.Name)]
public sealed class SearchParityTests(ParityFixture fixture) : IAsyncLifetime
{
    private const string DemoPassword = "123456";
    private const string Staff = "staff@example.com";

    private ParitySelectors S => fixture.Selectors;

    public Task InitializeAsync() => ExecuteAsync(
        """
        IF OBJECT_ID(N'dbo.p016_Tickets', N'U') IS NOT NULL DROP TABLE dbo.p016_Tickets;
        SELECT TicketId, TicketStatus, AssignedTo, Owner, Priority, LastUpdateBy, LastUpdateDate, CurrentStatusSetBy, CurrentStatusDate
        INTO dbo.p016_Tickets FROM dbo.Tickets;
        DELETE FROM dbo.TicketSubscribers;
        DELETE FROM dbo.UserSettings;
        """);

    public async Task DisposeAsync()
    {
        await fixture.ClosePagesAsync();
        await ExecuteAsync(
            """
            DELETE FROM dbo.TicketEventNotifications;
            DELETE FROM dbo.TicketEvents WHERE ForActivity NOT IN (32768, 65536);
            DELETE FROM dbo.TicketSubscribers;
            DELETE FROM dbo.UserSettings;
            UPDATE t SET t.TicketStatus = s.TicketStatus, t.AssignedTo = s.AssignedTo, t.Owner = s.Owner, t.Priority = s.Priority,
                t.LastUpdateBy = s.LastUpdateBy, t.LastUpdateDate = s.LastUpdateDate, t.CurrentStatusSetBy = s.CurrentStatusSetBy,
                t.CurrentStatusDate = s.CurrentStatusDate
            FROM dbo.Tickets t JOIN dbo.p016_Tickets s ON s.TicketId = t.TicketId;
            DROP TABLE dbo.p016_Tickets;
            """);
    }

    /// <summary>
    /// A comment saved on a ticket is indexed after the save; the quick search box of the signed-in bar sends its term to
    /// <c>/search?term=</c>, which shows the legend, the project line of a multi-project desk, and each ticket found as a panel: status,
    /// number and title linked to the ticket, project, tags, priority, category and type, the assigned and owning users, and the first
    /// 100 characters of its details without markup.
    /// </summary>
    [Fact]
    [Trait("Item", "P-016")]
    public async Task A_comment_saved_on_a_ticket_is_found_by_the_quick_search_and_links_to_the_ticket()
    {
        var id = await TicketIdAsync("Test Ticket K1");
        var page = await SignedInPageAsync(Staff);
        await CommentAsync(page, id, "Checked the periscope today.");

        await page.Locator(S.QuickSearchInput).FillAsync("periscope");
        await page.Locator(S.QuickSearchInput).PressAsync("Enter");
        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "search?term=periscope").ToString());
        await FoundAsync(page, "search?term=periscope", 1);

        await Assertions.Expect(page.Locator(S.SearchLegend)).ToHaveTextAsync("Search");
        await Assertions.Expect(page.Locator(S.SearchProjectAlert)).ToHaveTextAsync("Showing results from all projects");
        await Assertions.Expect(page.Locator(S.SearchResultHeadings)).ToHaveTextAsync(["Active", $"#{id}", "Test Ticket K1"]);
        await Assertions.Expect(page.Locator(S.SearchResultProject)).ToHaveTextAsync("Default");
        await Assertions.Expect(page.Locator(S.SearchResultTags)).ToHaveTextAsync(["test", "moretest"]);
        await Assertions.Expect(page.Locator(S.SearchResultSummary)).ToHaveTextAsync(
            [new Regex(@"^\s*Low Priority Software Problem\s*$"), new Regex(@"^\s*Assigned To: Admin User\s*$"), new Regex(@"^\s*Owned By: Regular User\s*$")]);
        await Assertions.Expect(page.Locator(S.SearchResultDetails)).ToHaveTextAsync(
            new Regex(@"^\s*Lorem ipsum dolor sit amet, consectetur adipiscing elit fusce vel sapien elit in malesuada semper mi\s+\.\.\.\s*$"));

        await page.Locator(S.SearchResultLinks).ClickAsync();

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, $"ticket/{id}").ToString());
        await Assertions.Expect(page.Locator(S.TicketHeader).Nth(2)).ToHaveTextAsync(new Regex(@"^\s*Test Ticket K1\s*$"));
    }

    /// <summary>
    /// <c>/search/{term}</c> searches as <c>/search?term=</c> does; with a project selected only that project's tickets are found, and the
    /// project line names it.
    /// </summary>
    [Fact]
    [Trait("Item", "P-016")]
    public async Task The_term_in_the_path_searches_too_and_a_selected_project_restricts_the_results()
    {
        var id = await TicketIdAsync("Test Ticket M1");
        var page = await SignedInPageAsync(Staff);
        await CommentAsync(page, id, "The submarine is late.");

        await FoundAsync(page, "search/submarine", 1);
        await Assertions.Expect(page.Locator(S.SearchResultHeadings).Nth(2)).ToHaveTextAsync(new Regex(@"^\s*Test Ticket M1\s*$"));

        await page.Locator(S.ProjectMenuToggle).ClickAsync();
        await page.Locator(S.ProjectMenuLinks).GetByText("NullSoft", new() { Exact = true }).ClickAsync();
        await Assertions.Expect(page.Locator(S.ProjectMenuToggle)).ToHaveTextAsync("NullSoft");
        await page.GotoAsync("search/submarine");

        await Assertions.Expect(page.Locator(S.SearchProjectAlert)).ToHaveTextAsync("Showing results from project: NullSoft");
        await Assertions.Expect(page.Locator(S.SearchResults)).ToHaveCountAsync(0);

        // DEV-59: the original shows nothing in the place of the results, Deskizr says that there is nothing.
        await Assertions.Expect(page.Locator(S.SearchEmptyState)).ToHaveCountAsync(fixture.Application == ParityApplication.Port ? 1 : 0);

        await page.Locator(S.ProjectMenuToggle).ClickAsync();
        await page.Locator(S.ProjectMenuLinks).GetByText("Default", new() { Exact = true }).ClickAsync();
        await Assertions.Expect(page.Locator(S.ProjectMenuToggle)).ToHaveTextAsync("Default");
        await page.GotoAsync("search/submarine");

        await Assertions.Expect(page.Locator(S.SearchProjectAlert)).ToHaveTextAsync("Showing results from project: Default");
        await Assertions.Expect(page.Locator(S.SearchResults)).ToHaveCountAsync(1);
    }

    /// <summary>
    /// A click anywhere on a result's panel opens its ticket, as the original's <c>Scripts/ticketdesk/search.js</c> makes each panel
    /// clickable to its first link (<c>Scripts/jquery.clickable-0.1.9.js</c>). The parity review's walk found it (BR-37).
    /// </summary>
    [Fact]
    [Trait("Item", "P-016")]
    public async Task A_click_anywhere_on_a_result_panel_opens_its_ticket()
    {
        var id = await TicketIdAsync("Test Ticket N1");
        var page = await SignedInPageAsync(Staff);
        await CommentAsync(page, id, "A bathysphere was seen.");
        await FoundAsync(page, "search?term=bathysphere", 1);

        await page.Locator(S.SearchResultDetails).ClickAsync();

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, $"ticket/{id}").ToString());
    }

    /// <summary><c>/search</c> without a term shows the legend and nothing else: no project line, no result.</summary>
    [Fact]
    [Trait("Item", "P-016")]
    public async Task A_search_without_a_term_shows_no_results_and_no_project_line()
    {
        var page = await SignedInPageAsync(Staff);

        await page.GotoAsync("search");

        await Assertions.Expect(page.Locator(S.SearchLegend)).ToHaveTextAsync("Search");
        await Assertions.Expect(page.Locator(S.SearchProjectAlert)).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator(S.SearchResults)).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator(S.SearchEmptyState)).ToHaveCountAsync(0);
    }

    /// <summary>
    /// Opens <paramref name="path"/> until it shows <paramref name="count"/> results: both index a save in the background (DEV-13), so the
    /// first search may come before the index has the ticket. Gives up after 30 seconds.
    /// </summary>
    private async Task FoundAsync(IPage page, string path, int count)
    {
        await Eventually.UntilAsync(
            async () =>
            {
                await page.GotoAsync(path);
                await Assertions.Expect(page.Locator(S.SearchLegend)).ToBeVisibleAsync();
                return await page.Locator(S.SearchResults).CountAsync() >= count;
            },
            TimeSpan.FromSeconds(30),
            TimeSpan.FromMilliseconds(500));
        await Assertions.Expect(page.Locator(S.SearchResults)).ToHaveCountAsync(count);
    }

    private async Task CommentAsync(IPage page, int ticketId, string comment)
    {
        await page.GotoAsync($"ticket/{ticketId}");
        await page.Locator($"{S.TicketActivityButtons}[data-ticket-activity='AddComment']").ClickAsync();
        await Assertions.Expect(page.Locator(S.ActivityCommentEditor)).ToBeVisibleAsync();
        await page.Locator(S.ActivityCommentEditor).FillAsync(comment);
        await page.Locator(S.ActivitySubmit).ClickAsync();
        await Assertions.Expect(page.Locator(S.TicketEventTitles).First).ToHaveTextAsync("HelpDesk User added comment");
    }

    private async Task<IPage> SignedInPageAsync(string userName)
    {
        var page = await fixture.NewPageAsync();
        await page.GotoAsync("user/sign-in");
        await page.Locator(S.SignInUserNameOrEmail).FillAsync(userName);
        await page.Locator(S.SignInPassword).FillAsync(DemoPassword);
        await page.Locator(S.SignInSubmit).ClickAsync();
        await Assertions.Expect(page).ToHaveURLAsync(fixture.BaseUrl.ToString());
        await Assertions.Expect(page.Locator(S.UserMenuToggle)).ToBeVisibleAsync();
        return page;
    }

    private async Task<int> TicketIdAsync(string title)
    {
        await using var connection = new SqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT TicketId FROM dbo.Tickets WHERE Title = @title;";
        command.Parameters.AddWithValue("@title", title);
        var id = await command.ExecuteScalarAsync();
        id.ShouldNotBeNull();
        return (int)id;
    }

    private async Task ExecuteAsync(string sql)
    {
        await using var connection = new SqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }
}
