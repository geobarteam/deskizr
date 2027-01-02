using Microsoft.Playwright;

namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// Roadmap item P-017: the search index management. Original: <c>TicketDesk.Web.Client/Controllers/SearchManagerController.cs</c>
/// (<c>/admin/search-manager</c>, <c>remove-index</c> and <c>populate-index</c>, administrators only) and
/// <c>Views/SearchManager/Index.cshtml</c> (the header, the two actions, "Removed" or "Populated" after one). The actions are GET links on
/// the original and POSTs on the port (DEV-7): a test clicks the action by its text and asserts what the page then shows. The index is
/// left populated from every ticket, as the port's start leaves it.
/// </summary>
[Collection(SearchManagerParityGroup.Name)]
public sealed class SearchManagerParityTests(SearchManagerParityFixture fixture) : IAsyncLifetime
{
    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => fixture.ClosePagesAsync();

    private const string DemoPassword = "123456";

    private ParitySelectors S => fixture.Selectors;

    /// <summary>The administrator's menu entry opens the page: its title, header and two actions, and no outcome yet.</summary>
    [Fact]
    [Trait("Item", "P-017")]
    public async Task The_search_manager_shows_its_header_and_its_two_actions()
    {
        var page = await AdministratorPageAsync();

        await page.Locator(S.AdminMenuToggle).ClickAsync();
        await page.Locator(S.AdminMenuLinks).GetByText("Search Management", new() { Exact = true }).ClickAsync();

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "admin/search-manager").ToString());
        await Assertions.Expect(page).ToHaveTitleAsync(new System.Text.RegularExpressions.Regex("Search Manager"));
        await Assertions.Expect(page.Locator(S.SearchManagerHeader)).ToHaveTextAsync("Manage Search");
        await Assertions.Expect(page.Locator(S.SearchManagerActions)).ToHaveTextAsync(["Remove Search Index", "Populate Search Index"]);
        await Assertions.Expect(page.Locator(S.SearchManagerOutcomes)).ToHaveCountAsync(0);
    }

    /// <summary>
    /// Remove deletes the index: "Removed", and a search then fails, since the original's searcher finds no index files
    /// (<c>LuceneSearchLocatorProvider.cs:41</c>), so no search page and no result is shown, only the error page, whose content is
    /// DEV-3's; populate rebuilds it from every ticket: "Populated", and the search finds the ticket again.
    /// </summary>
    [Fact]
    [Trait("Item", "P-017")]
    public async Task Remove_empties_the_index_and_populate_rebuilds_it_from_every_ticket()
    {
        var page = await AdministratorPageAsync();
        await page.GotoAsync("admin/search-manager");

        await page.Locator(S.SearchManagerActions).GetByText("Remove Search Index", new() { Exact = true }).ClickAsync();

        await Assertions.Expect(page.Locator(S.SearchManagerOutcomes)).ToHaveTextAsync(["Removed"]);
        await page.GotoAsync("search/K1");
        await Assertions.Expect(page.Locator(S.ErrorPageMarker)).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator(S.SearchLegend)).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator(S.SearchResults)).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator(S.SearchEmptyState)).ToHaveCountAsync(0);

        await page.GotoAsync("admin/search-manager");
        await page.Locator(S.SearchManagerActions).GetByText("Populate Search Index", new() { Exact = true }).ClickAsync();

        await Assertions.Expect(page.Locator(S.SearchManagerOutcomes)).ToHaveTextAsync(["Populated"]);
        await page.GotoAsync("search/K1");
        // The same marker that found no search page above finds it here, so its absence there means something.
        await Assertions.Expect(page.Locator(S.SearchLegend)).ToHaveTextAsync("Search");
        await Assertions.Expect(page.Locator(S.SearchResultHeadings).Nth(2)).ToHaveTextAsync(new System.Text.RegularExpressions.Regex(@"^\s*Test Ticket K1\s*$"));
        await Assertions.Expect(page.Locator(S.SearchResults)).ToHaveCountAsync(1);
    }

    private async Task<IPage> AdministratorPageAsync()
    {
        var page = await fixture.NewPageAsync();
        await page.GotoAsync("user/sign-in");
        await page.Locator(S.SignInUserNameOrEmail).FillAsync("admin@example.com");
        await page.Locator(S.SignInPassword).FillAsync(DemoPassword);
        await page.Locator(S.SignInSubmit).ClickAsync();
        await Assertions.Expect(page).ToHaveURLAsync(fixture.BaseUrl.ToString());
        await Assertions.Expect(page.Locator(S.UserMenuToggle)).ToBeVisibleAsync();
        return page;
    }
}
