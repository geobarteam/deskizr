using Microsoft.Data.SqlClient;
using Microsoft.Playwright;
using Shouldly;

namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// Roadmap item P-008: the ticket center. Original: <c>TicketDesk.Web.Client/Controllers/TicketCenterController.cs</c>, its view model
/// <c>Models/TicketCenterListViewModel.cs</c> and <c>Models/FilterBarViewModel.cs</c>, the views under <c>Views/TicketCenter/</c> and
/// the user's list settings (<c>TicketDesk.Domain/Model/UserSettingsModel/UserTicketListModel/UserTicketListSetting.cs</c>). Each test
/// starts from no user settings, the same SQL on both, so every user starts on the default lists. A row is compared by its cells up to
/// the due date: the created and updated dates are the moment each application seeded its demo data. Paging, sorting and filtering
/// re-render the list in place on both (the original by Ajax partials, the port by the API, DEV-27); reset is a JSON request (DEV-7).
/// No demo ticket has a due date, so the word of a due or overdue one (DEV-57) is the page test's; an empty list says so on Deskizr only (DEV-59).
/// </summary>
[Collection(ParityGroup.Name)]
public sealed class TicketCenterParityTests(ParityFixture fixture) : IAsyncLifetime
{
    private const string DemoPassword = "123456";
    private const string Staff = "staff@example.com";
    private const string Regular = "user@example.com";

    private const string UnassignedRow = "#1 Test Unassigned Ticket Default|Active|Regular User||Problem|Hardware|Low||";

    private static readonly string[] s_defaultOpenHeaders =
        ["ID", "Title", "Status[1]", "Owner", "Assigned", "Type", "Category", "Priority", "Target[2]", "Due[3]", "Created", "Updated[4]"];

    private ParitySelectors S => fixture.Selectors;

    public Task InitializeAsync() => ExecuteAsync("DELETE FROM dbo.UserSettings;");

    public async Task DisposeAsync()
    {
        await fixture.ClosePagesAsync();
        await ExecuteAsync("DELETE FROM dbo.UserSettings;");
    }

    [Theory]
    [Trait("Item", "P-008")]
    [InlineData(Staff, new[] { "Unassigned", "My Assigned", "My Tickets", "Open Tickets", "Ticket History" }, "Unassigned", new[] { 1 })]
    [InlineData(Regular, new[] { "My Tickets", "Open Tickets", "Ticket History" }, "My Tickets",
        new[] { 1, 2, 4, 6, 8, 10, 12, 14, 16, 18, 20, 22, 24, 26, 28, 30, 32, 34, 36 })]
    public async Task Each_user_sees_the_lists_of_the_role_and_opens_on_its_first(string userName, string[] lists, string active, int[] ids)
    {
        var page = await SignedInPageAsync(userName);

        await page.GotoAsync("tickets");

        await Assertions.Expect(page.Locator(S.TicketListMenuLinks)).ToHaveTextAsync(lists);
        await Assertions.Expect(page.Locator(S.TicketListActiveMenuLink)).ToHaveTextAsync(active);
        (await TicketIdsAsync(page)).ShouldBe(ids);
        (await RowsAsync(page))[0].ShouldBe(UnassignedRow);
    }

    [Fact]
    [Trait("Item", "P-008")]
    public async Task The_open_tickets_show_twenty_a_page_with_the_pager_and_the_total()
    {
        var page = await SignedInPageAsync(Staff);

        await page.GotoAsync("tickets/opentickets");

        await Assertions.Expect(page.Locator(S.TicketListHeaders)).ToHaveTextAsync(s_defaultOpenHeaders);
        await Assertions.Expect(page.Locator(S.TicketListTotal)).ToHaveTextAsync("of 36");
        await Assertions.Expect(page.Locator(S.TicketListPager)).ToHaveTextAsync(["1", "2", "»"]);
        (await TicketIdsAsync(page)).ShouldBe([1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 14, 15, 16, 17, 18, 19, 20, 21]);
        (await RowsAsync(page))[1].ShouldBe("#2 Test Ticket A Default|Active|Regular User|Admin User|Problem|Software|Low||");

        await page.Locator(S.TicketListPager).GetByText("2", new() { Exact = true }).ClickAsync();

        await Assertions.Expect(page.Locator(S.TicketListPager)).ToHaveTextAsync(["«", "1", "2"]);
        (await TicketIdsAsync(page)).ShouldBe([22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35, 36, 37]);
        page.Url.ShouldBe(new Uri(fixture.BaseUrl, "tickets/opentickets").ToString());
    }

    /// <summary>A list of one page that has rows shows the pager with its one page; a list without rows shows none (the parity review, 2026-12-12).</summary>
    [Fact]
    [Trait("Item", "P-008")]
    public async Task A_list_of_one_page_shows_the_pager_with_that_page()
    {
        var page = await SignedInPageAsync(Staff);

        await page.GotoAsync("tickets/unassigned");

        await Assertions.Expect(page.Locator(S.TicketListTotal)).ToHaveTextAsync("of 1");
        await Assertions.Expect(page.Locator(S.TicketListPager)).ToHaveTextAsync(["1"]);
        await Assertions.Expect(page.Locator(S.TicketListCurrentPage)).ToHaveTextAsync("1");

        await page.GotoAsync("tickets/mytickets");

        await Assertions.Expect(page.Locator(S.TicketListTotal)).ToHaveTextAsync("of 0");
        await Assertions.Expect(page.Locator(S.TicketListPager)).ToHaveCountAsync(0);

        // DEV-59: the original shows nothing in the place of the rows, Deskizr says that there is nothing.
        await Assertions.Expect(page.Locator(S.TicketListEmptyState)).ToHaveCountAsync(fixture.Application == ParityApplication.Port ? 1 : 0);
    }

    [Fact]
    [Trait("Item", "P-008")]
    public async Task A_page_of_a_list_opens_by_its_address()
    {
        var page = await SignedInPageAsync(Staff);

        await page.GotoAsync("tickets/opentickets/2");

        await Assertions.Expect(page.Locator(S.TicketListPager)).ToHaveTextAsync(["«", "1", "2"]);
        (await TicketIdsAsync(page)).ShouldBe([22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35, 36, 37]);
    }

    [Fact]
    [Trait("Item", "P-008")]
    public async Task A_click_on_a_column_sorts_by_it_a_second_reverses_it_and_the_sort_is_kept()
    {
        var page = await SignedInPageAsync(Staff);
        await page.GotoAsync("tickets/opentickets");
        await Assertions.Expect(page.Locator(S.TicketListHeaders)).ToHaveTextAsync(s_defaultOpenHeaders);

        await HeaderLink(page, "Title").ClickAsync();

        await Assertions.Expect(page.Locator(S.TicketListHeaders))
            .ToHaveTextAsync(["ID", "Title[1]", "Status", "Owner", "Assigned", "Type", "Category", "Priority", "Target", "Due", "Created", "Updated"]);
        (await TicketIdsAsync(page)).Take(5).ShouldBe([2, 20, 3, 21, 4]);

        await HeaderLink(page, "Title").ClickAsync();

        await Assertions.Expect(page.Locator(S.TicketListRows).First).ToContainTextAsync("#1 ");
        (await TicketIdsAsync(page)).Take(5).ShouldBe([1, 37, 19, 36, 18]);

        await page.GotoAsync("tickets/opentickets");

        await Assertions.Expect(page.Locator(S.TicketListHeaders).Nth(1)).ToHaveTextAsync("Title[1]");
        (await TicketIdsAsync(page)).Take(5).ShouldBe([1, 37, 19, 36, 18]);
    }

    [Fact]
    [Trait("Item", "P-008")]
    public async Task A_shift_click_adds_a_column_to_the_sort_or_takes_it_out()
    {
        var page = await SignedInPageAsync(Staff);
        await page.GotoAsync("tickets/opentickets");
        await Assertions.Expect(page.Locator(S.TicketListHeaders)).ToHaveTextAsync(s_defaultOpenHeaders);

        await HeaderLink(page, "Title").ClickAsync(new() { Modifiers = [KeyboardModifier.Shift] });

        await Assertions.Expect(page.Locator(S.TicketListHeaders))
            .ToHaveTextAsync(["ID", "Title[5]", "Status[1]", "Owner", "Assigned", "Type", "Category", "Priority", "Target[2]", "Due[3]", "Created", "Updated[4]"]);

        await HeaderLink(page, "Status").ClickAsync(new() { Modifiers = [KeyboardModifier.Shift] });

        await Assertions.Expect(page.Locator(S.TicketListHeaders))
            .ToHaveTextAsync(["ID", "Title[4]", "Status", "Owner", "Assigned", "Type", "Category", "Priority", "Target[1]", "Due[2]", "Created", "Updated[3]"]);
    }

    [Fact]
    [Trait("Item", "P-008")]
    public async Task The_filters_and_the_page_size_change_the_list_and_are_kept()
    {
        var page = await SignedInPageAsync(Staff);
        await page.GotoAsync("tickets/opentickets");
        await Assertions.Expect(page.Locator(S.TicketListTotal)).ToHaveTextAsync("of 36");
        await Assertions.Expect(page.Locator(S.TicketListStatusFilter)).ToBeDisabledAsync();
        await Assertions.Expect(await fixture.OpenChoicesAsync(page, S.TicketListOwnerFilter))
            .ToHaveTextAsync(["-- anyone --", "Regular User"]);
        await fixture.CloseChoicesAsync(page);
        await Assertions.Expect(await fixture.OpenChoicesAsync(page, S.TicketListAssignedFilter))
            .ToHaveTextAsync(["-- anyone --", "-- unassigned --", "HelpDesk User"]);
        await fixture.CloseChoicesAsync(page);

        await fixture.ChooseAsync(page, S.TicketListOwnerFilter, "Regular User");

        await Assertions.Expect(page.Locator(S.TicketListTotal)).ToHaveTextAsync("of 19");

        await fixture.ChooseAsync(page, S.TicketListAssignedFilter, "-- unassigned --");

        await Assertions.Expect(page.Locator(S.TicketListTotal)).ToHaveTextAsync("of 1");
        (await RowsAsync(page)).ShouldBe([UnassignedRow]);

        await fixture.ChooseAsync(page, S.TicketListOwnerFilter, "-- anyone --");
        await Assertions.Expect(page.Locator(S.TicketListTotal)).ToHaveTextAsync("of 1");
        // the total stays the same, so the owner filter's request is waited for by the network going quiet before the next change
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await fixture.ChooseAsync(page, S.TicketListAssignedFilter, "-- anyone --");
        await Assertions.Expect(page.Locator(S.TicketListTotal)).ToHaveTextAsync("of 36");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await fixture.ChooseAsync(page, S.TicketListPageSize, "10");

        await Assertions.Expect(page.Locator(S.TicketListPager)).ToHaveTextAsync(["1", "2", "3", "4", "»"]);
        var ids = await TicketIdsAsync(page);
        await Eventually.UntilAsync(async () => (ids = await TicketIdsAsync(page)).SequenceEqual([1, 2, 3, 4, 5, 6, 7, 8, 9, 10]), TimeSpan.FromSeconds(30));
        ids.ShouldBe([1, 2, 3, 4, 5, 6, 7, 8, 9, 10]);

        await page.GotoAsync("tickets/opentickets");

        await fixture.ExpectChosenAsync(page, S.TicketListPageSize, "10", "10");
        await Assertions.Expect(page.Locator(S.TicketListPager)).ToHaveTextAsync(["1", "2", "3", "4", "»"]);
    }

    [Fact]
    [Trait("Item", "P-008")]
    public async Task The_status_filter_of_a_list_that_allows_it_selects_by_status()
    {
        var page = await SignedInPageAsync(Staff);
        await page.GotoAsync("tickets/unassigned");
        await fixture.ExpectChosenAsync(page, S.TicketListStatusFilter, "Open", "-- open --");
        await Assertions.Expect(page.Locator(S.TicketListAssignedFilter)).ToBeDisabledAsync();

        await fixture.ChooseAsync(page, S.TicketListStatusFilter, "Closed");

        await Assertions.Expect(page.Locator(S.TicketListTotal)).ToHaveTextAsync("of 0");
        (await RowsAsync(page)).ShouldBeEmpty();
        await Assertions.Expect(page.Locator(S.TicketListPager)).ToHaveCountAsync(0);

        await fixture.ChooseAsync(page, S.TicketListStatusFilter, "-- any --");

        await Assertions.Expect(page.Locator(S.TicketListTotal)).ToHaveTextAsync("of 1");
    }

    [Fact]
    [Trait("Item", "P-008")]
    public async Task Reset_lists_brings_back_the_default_lists()
    {
        var page = await SignedInPageAsync(Staff);
        await page.GotoAsync("tickets/opentickets");
        await HeaderLink(page, "Title").ClickAsync();
        await Assertions.Expect(page.Locator(S.TicketListHeaders).Nth(1)).ToHaveTextAsync("Title[1]");

        await page.Locator(S.ResetListsLink).ClickAsync();
        await page.Locator(S.ResetListsConfirm).ClickAsync();

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "tickets").ToString());
        await Assertions.Expect(page.Locator(S.TicketListActiveMenuLink)).ToHaveTextAsync("Unassigned");
        await page.GotoAsync("tickets/opentickets");
        await Assertions.Expect(page.Locator(S.TicketListHeaders)).ToHaveTextAsync(s_defaultOpenHeaders);
    }

    [Theory]
    [Trait("Item", "P-008")]
    [InlineData("NullSoft", "of 0")]
    [InlineData("Default", "of 36")]
    public async Task The_lists_hold_only_the_tickets_of_the_selected_project(string project, string total)
    {
        await ExecuteAsync(
            "INSERT INTO dbo.UserSettings (UserId, ListSettingsJson, SelectedProjectId) SELECT Id, NULL, (SELECT ProjectId FROM dbo.Projects WHERE ProjectName = @project) FROM dbo.IdentityUsers WHERE UserName = @user;",
            ("@project", project),
            ("@user", Staff));
        var page = await SignedInPageAsync(Staff);

        await page.GotoAsync("tickets/opentickets");

        await Assertions.Expect(page.Locator(S.TicketListTotal)).ToHaveTextAsync(total);
    }

    private ILocator HeaderLink(IPage page, string text) =>
        page.Locator(S.TicketListHeaderLinks).GetByText(text, new() { Exact = true });

    private Task<string[]> RowsAsync(IPage page) => fixture.TicketRowsAsync(page);

    private async Task<int[]> TicketIdsAsync(IPage page) =>
        [.. (await RowsAsync(page)).Select(row => int.Parse(row[1..row.IndexOf(' ', StringComparison.Ordinal)], System.Globalization.CultureInfo.InvariantCulture))];

    /// <summary>A page signed in as <paramref name="userName"/> (password 123456), waited for until the account menu names the user.</summary>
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

    private async Task ExecuteAsync(string sql, params (string Name, string Value)[] parameters)
    {
        await using var connection = new SqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        await command.ExecuteNonQueryAsync();
    }
}
