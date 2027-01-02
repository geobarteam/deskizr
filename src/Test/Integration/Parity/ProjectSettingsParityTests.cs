using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.Playwright;
using Shouldly;

namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// Roadmap item P-018: the project administration. Original: <c>TicketDesk.Web.Client/Controllers/ProjectSettingsController.cs</c>
/// (<c>/admin/projects</c>, <c>/admin/project/new</c>, <c>/admin/project/{id}</c>, <c>/admin/project/delete/{id}</c>, administrators only)
/// and <c>Views/ProjectSettings/</c>. The forms post JSON to the API on the port (DEV-7); the port's markup keeps the original's ids and
/// classes, so the selectors below hold on both. The demo data has two projects, Default (37 tickets) and NullSoft (none); each test puts
/// back what it changed, with the same SQL on both: NullSoft under its own id, the tickets' project and last update, the events, the
/// subscribers and the user settings, since a delete marks the tickets it moves (roadmap Q-12) and a page shown writes its user's settings.
/// </summary>
[Collection(ParityGroup.Name)]
public sealed class ProjectSettingsParityTests(ParityFixture fixture) : IAsyncLifetime
{
    private const string DemoPassword = "123456";
    private const string Rows = "main table tr.clickable";
    private const string Name = "#ProjectName";
    private const string Description = "#ProjectDescription";
    private const string Save = "main button.btn-success";
    private const string DeleteOption = "main a.btn-danger";
    private const string DeleteDialog = "#delete-confirm";
    private const string ReassignTo = "#delete-confirm #ReassignTo";
    private const string DeleteSubmit = "#delete-confirm button.btn-primary";
    private const string ReassignError = "#delete-confirm .field-validation-error";

    private const string RestoreSql = """
        DELETE FROM dbo.Projects WHERE ProjectName = N'Alpha';
        UPDATE dbo.Projects SET ProjectName = N'NullSoft', ProjectDescription = N'NullSoft Rocks' WHERE ProjectId = 2;
        IF NOT EXISTS (SELECT 1 FROM dbo.Projects WHERE ProjectId = 2)
        BEGIN
            SET IDENTITY_INSERT dbo.Projects ON;
            INSERT INTO dbo.Projects (ProjectId, ProjectName, ProjectDescription) VALUES (2, N'NullSoft', N'NullSoft Rocks');
            SET IDENTITY_INSERT dbo.Projects OFF;
        END
        UPDATE dbo.Tickets SET ProjectId = 1 WHERE ProjectId <> 1;
        """;

    private const string AdminId = "64165817-9cb5-472f-8bfb-6a35ca54be6a";
    private const string StaffId = "72bdddfb-805a-4883-94b9-aa494f5f52dc";
    private const string RegularId = "17f78f38-fa68-445f-90de-38896140db28";

    private const string KeepTicketsSql = """
        IF OBJECT_ID(N'dbo.p018_Tickets', N'U') IS NOT NULL DROP TABLE dbo.p018_Tickets;
        SELECT TicketId, LastUpdateBy, LastUpdateDate INTO dbo.p018_Tickets FROM dbo.Tickets;
        DELETE FROM dbo.TicketSubscribers;
        DELETE FROM dbo.UserSettings;
        """;

    private const string RestoreTicketsSql = """
        DELETE FROM dbo.TicketEventNotifications;
        DELETE FROM dbo.TicketEvents WHERE ForActivity NOT IN (32768, 65536);
        DELETE FROM dbo.TicketSubscribers;
        DELETE FROM dbo.UserSettings;
        UPDATE t SET t.LastUpdateBy = s.LastUpdateBy, t.LastUpdateDate = s.LastUpdateDate
        FROM dbo.Tickets t JOIN dbo.p018_Tickets s ON s.TicketId = t.TicketId;
        DROP TABLE dbo.p018_Tickets;
        """;

    private ParitySelectors S => fixture.Selectors;

    public async Task InitializeAsync()
    {
        await ExecuteAsync(RestoreSql);
        await ExecuteAsync(KeepTicketsSql);
    }

    public async Task DisposeAsync()
    {
        await fixture.ClosePagesAsync();
        await ExecuteAsync(RestoreSql);
        await ExecuteAsync(RestoreTicketsSql);
    }

    /// <summary>The administrator menu's "Manage Projects" opens the list: each project with its description and its number of tickets.</summary>
    [Fact]
    [Trait("Item", "P-018")]
    public async Task The_list_shows_each_project_with_its_description_and_its_tickets()
    {
        var page = await AdministratorPageAsync();

        await page.Locator(S.AdminMenuToggle).ClickAsync();
        await page.Locator(S.AdminMenuLinks).GetByText("Manage Projects", new() { Exact = true }).ClickAsync();

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "admin/projects").ToString());
        await Assertions.Expect(page).ToHaveTitleAsync(new Regex("Project Settings"));
        await Assertions.Expect(page.Locator("main legend")).ToHaveTextAsync(new Regex(@"^\s*Manage Projects\s*$"));
        await Assertions.Expect(page.Locator("main table th")).ToHaveTextAsync([new Regex("Project"), new Regex("Description"), new Regex("Tickets")]);
        await Assertions.Expect(page.Locator($"{Rows} td")).ToHaveTextAsync(
            [Cell("Default"), Cell("Default project"), Cell("37"), Cell("NullSoft"), Cell("NullSoft Rocks"), Cell("0")]);
        await Assertions.Expect(page.Locator($"{Rows} td a").First).ToHaveAttributeAsync("href", new Regex("/admin/project/1$"));
        await Assertions.Expect(page.Locator("main .panel-footer a")).ToHaveTextAsync(new Regex(@"^\s*New Project\s*$"));
        await Assertions.Expect(page.Locator("#collapseProjectDescription")).ToBeHiddenAsync();

        await page.Locator("main legend .btn-link").ClickAsync();

        await Assertions.Expect(page.Locator("#collapseProjectDescription")).ToContainTextAsync("Projects are top-level containers for grouping tickets.");
        await Assertions.Expect(page.Locator("#collapseProjectDescription")).ToBeVisibleAsync();
    }

    /// <summary>A click anywhere on a project's row opens its edit page, as its name's link does.</summary>
    [Fact]
    [Trait("Item", "P-018")]
    public async Task A_click_on_a_row_opens_the_projects_edit_page()
    {
        var page = await AdministratorPageAsync();
        await page.GotoAsync("admin/projects");

        await page.Locator($"{Rows} td").GetByText("NullSoft Rocks", new() { Exact = true }).ClickAsync();

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "admin/project/2").ToString());
        await Assertions.Expect(page).ToHaveTitleAsync(new Regex("Edit Project"));
        await Assertions.Expect(page.Locator("main legend")).ToHaveTextAsync("Edit Project");
        await Assertions.Expect(page.Locator("main h2")).ToHaveTextAsync("Project Details");
        await Assertions.Expect(page.Locator(Name)).ToHaveValueAsync("NullSoft");
        await Assertions.Expect(page.Locator(Description)).ToHaveValueAsync("NullSoft Rocks");
        await Assertions.Expect(page.Locator(DeleteOption)).ToHaveTextAsync(new Regex(@"^\s*Delete\s*$"));
        await Assertions.Expect(page.Locator(DeleteDialog)).ToBeHiddenAsync();
    }

    /// <summary>A new project without a name is refused with the field's message; with one it is created and the list shows it.</summary>
    [Fact]
    [Trait("Item", "P-018")]
    public async Task A_new_project_needs_a_name_and_is_then_listed()
    {
        var page = await AdministratorPageAsync();
        await page.GotoAsync("admin/projects");
        await page.Locator("main .panel-footer a").ClickAsync();
        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "admin/project/new").ToString());
        await Assertions.Expect(page).ToHaveTitleAsync(new Regex("New Project"));
        await Assertions.Expect(page.Locator("main legend")).ToHaveTextAsync("Create Project");

        await page.Locator(Save).ClickAsync();

        await Assertions.Expect(page.Locator(S.ValidationSummary)).ToHaveTextAsync(["The Project Name field is required."]);
        page.Url.ShouldBe(new Uri(fixture.BaseUrl, "admin/project/new").ToString());

        await page.Locator(Name).FillAsync("Alpha");
        await page.Locator(Description).FillAsync("The alpha project");
        await page.Locator(Save).ClickAsync();

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "admin/projects").ToString());
        await Assertions.Expect(page.Locator($"{Rows}:has-text('Alpha') td")).ToHaveTextAsync([Cell("Alpha"), Cell("The alpha project"), Cell("0")]);
        (await LinesAsync("SELECT ProjectName + N'|' + ProjectDescription FROM dbo.Projects WHERE ProjectName = N'Alpha';")).ShouldBe(["Alpha|The alpha project"]);
    }

    /// <summary>A save that changes nothing stays on the edit page (the original's save counts no change); a change goes back to the list.</summary>
    [Fact]
    [Trait("Item", "P-018")]
    public async Task A_change_is_saved_and_listed_and_a_save_without_change_stays_on_the_page()
    {
        var page = await AdministratorPageAsync();
        await page.GotoAsync("admin/project/2");
        await Assertions.Expect(page.Locator(Name)).ToHaveValueAsync("NullSoft");

        await page.Locator(Save).ClickAsync();

        await Assertions.Expect(page.Locator(Name)).ToHaveValueAsync("NullSoft");
        page.Url.ShouldBe(new Uri(fixture.BaseUrl, "admin/project/2").ToString());

        await page.Locator(Name).FillAsync("NullSoft Two");
        await page.Locator(Description).FillAsync("");
        await page.Locator(Save).ClickAsync();

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "admin/projects").ToString());
        await Assertions.Expect(page.Locator($"{Rows} td")).ToHaveTextAsync(
            [Cell("Default"), Cell("Default project"), Cell("37"), Cell("NullSoft Two"), Cell(""), Cell("0")]);
        (await LinesAsync("SELECT ProjectName + N'|' + COALESCE(ProjectDescription, N'(null)') FROM dbo.Projects WHERE ProjectId = 2;")).ShouldBe(["NullSoft Two|(null)"]);
    }

    /// <summary>
    /// The delete asks for the project the tickets go to, refuses without one, then moves the tickets, removes the project and lands on
    /// the list (the original's redirect to the deleted project's edit page, which sends it to the list).
    /// </summary>
    [Fact]
    [Trait("Item", "P-018")]
    public async Task A_delete_moves_the_tickets_to_the_chosen_project_and_lands_on_the_list()
    {
        await ExecuteAsync("UPDATE dbo.Tickets SET ProjectId = 2 WHERE TicketId = (SELECT MIN(TicketId) FROM dbo.Tickets);");
        var page = await AdministratorPageAsync();
        await page.GotoAsync("admin/project/2");

        await page.Locator(DeleteOption).ClickAsync();

        await Assertions.Expect(page.Locator(DeleteDialog)).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator($"{DeleteDialog} .modal-title")).ToHaveTextAsync("Are you sure you want to delete this project?");
        await Assertions.Expect(page.Locator($"{DeleteDialog} .alert-danger")).ToHaveTextAsync(new Regex(@"^\s*This action cannot be undone\.\s*$"));
        await Assertions.Expect(page.Locator($"{ReassignTo} option")).ToHaveTextAsync(["-- select --", "Default"]);

        await page.Locator(ReassignTo).SelectOptionAsync(new SelectOptionValue { Label = "Default" });
        await page.Locator(DeleteSubmit).ClickAsync();

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "admin/projects").ToString());
        await Assertions.Expect(page.Locator($"{Rows} td")).ToHaveTextAsync([Cell("Default"), Cell("Default project"), Cell("37")]);
        (await LinesAsync("SELECT CONVERT(nvarchar(10), COUNT(*)) FROM dbo.Projects WHERE ProjectId = 2 UNION ALL SELECT CONVERT(nvarchar(10), COUNT(*)) FROM dbo.Tickets WHERE ProjectId <> 1;"))
            .ShouldBe(["0", "0"]);
    }

    /// <summary>
    /// The delete's save marks every ticket it moves (<c>TdDomainContext.cs:286-353</c>, <c>Ticket.cs:295-309</c>; roadmap Q-12): last updated
    /// by the administrator at that moment, its owner and its assignee subscribed, each once. Ticket 1 has no assignee and a watcher, ticket
    /// 2's owner is subscribed already, ticket 3's owner is its assignee, ticket 4 is not moved. The status and who set it stay, and no event
    /// and no notification is written.
    /// </summary>
    [Fact]
    [Trait("Item", "P-018")]
    public async Task A_delete_marks_the_tickets_it_moves_updated_and_subscribes_their_owner_and_assignee()
    {
        await ExecuteAsync($"""
            UPDATE dbo.Tickets SET ProjectId = 2 WHERE TicketId IN (1, 2, 3);
            INSERT INTO dbo.TicketSubscribers (TicketId, SubscriberId) VALUES (1, N'{StaffId}'), (2, N'{RegularId}');
            """);

        await DeleteNullSoftAsync(await AdministratorPageAsync());

        (await LinesAsync("""
            SELECT CONCAT(t.TicketId, N'|', t.ProjectId, N'|', t.LastUpdateBy, N'|',
                CASE WHEN ABS(DATEDIFF(second, t.LastUpdateDate, SYSDATETIMEOFFSET())) < 300 AND DATEPART(tz, t.LastUpdateDate) = DATEPART(tz, SYSDATETIMEOFFSET())
                    THEN N'now' ELSE N'before' END,
                N'|', t.TicketStatus, N'|', t.CurrentStatusSetBy)
            FROM dbo.Tickets t WHERE t.TicketId <= 4 ORDER BY t.TicketId;
            """)).ShouldBe([$"1|1|{AdminId}|now|0|{StaffId}", $"2|1|{AdminId}|now|0|{StaffId}", $"3|1|{AdminId}|now|0|{StaffId}", $"4|1|{StaffId}|before|0|{StaffId}"]);
        (await LinesAsync("SELECT CONCAT(TicketId, N'|', SubscriberId) FROM dbo.TicketSubscribers ORDER BY TicketId, SubscriberId;"))
            .ShouldBe([$"1|{RegularId}", $"1|{StaffId}", $"2|{RegularId}", $"2|{AdminId}", $"3|{AdminId}"]);
        (await LinesAsync("SELECT CONCAT((SELECT COUNT(*) FROM dbo.TicketEvents), N'|', (SELECT COUNT(*) FROM dbo.TicketEventNotifications));")).ShouldBe(["37|0"]);
    }

    /// <summary>
    /// The delete's save sets the selected project of every user who had the deleted one selected to 0, all projects
    /// (<c>TdDomainContext.cs:294-307</c>); a user with another project selected keeps it.
    /// </summary>
    [Fact]
    [Trait("Item", "P-018")]
    public async Task A_delete_clears_the_selection_of_the_users_who_had_the_project_selected()
    {
        await ExecuteAsync($"INSERT INTO dbo.UserSettings (UserId, SelectedProjectId) VALUES (N'{StaffId}', 2), (N'{RegularId}', 1);");

        await DeleteNullSoftAsync(await AdministratorPageAsync());

        (await LinesAsync($"SELECT CONCAT(UserId, N'|', SelectedProjectId) FROM dbo.UserSettings WHERE UserId IN (N'{StaffId}', N'{RegularId}') ORDER BY SelectedProjectId;"))
            .ShouldBe([$"{StaffId}|0", $"{RegularId}|1"]);
    }

    /// <summary>
    /// The tickets a delete moves are indexed again after its save (<c>App_Start/Startup.Search.cs:35-61</c>), so a search in the project they
    /// moved to finds them: the index holds each ticket's project (<c>LuceneSearchLocatorProvider.cs:52-55</c>).
    /// </summary>
    [Fact]
    [Trait("Item", "P-018")]
    public async Task A_ticket_a_delete_moved_is_found_by_a_search_in_the_project_it_moved_to()
    {
        await ExecuteAsync("UPDATE dbo.Tickets SET ProjectId = 2 WHERE TicketId = 5;");
        var page = await AdministratorPageAsync();
        await page.GotoAsync("ticket/5");
        await page.Locator($"{S.TicketActivityButtons}[data-ticket-activity='AddComment']").ClickAsync();
        await Assertions.Expect(page.Locator(S.ActivityCommentEditor)).ToBeVisibleAsync();
        await page.Locator(S.ActivityCommentEditor).FillAsync("A narwhal was seen.");
        await page.Locator(S.ActivitySubmit).ClickAsync();
        await Assertions.Expect(page.Locator(S.TicketEventTitles).First).ToHaveTextAsync("Admin User added comment");
        await SelectProjectAsync(2);
        await FoundAsync(page, "search/narwhal");

        await DeleteNullSoftAsync(page);
        await SelectProjectAsync(1);

        await FoundAsync(page, "search/narwhal");
        await Assertions.Expect(page.Locator(S.SearchResultHeadings).Nth(2)).ToHaveTextAsync(Cell("Test Ticket D"));
    }

    /// <summary>The delete without a project chosen for the tickets is refused with the list's message, and deletes nothing.</summary>
    [Fact]
    [Trait("Item", "P-018")]
    public async Task A_delete_without_a_project_for_the_tickets_is_refused()
    {
        var page = await AdministratorPageAsync();
        await page.GotoAsync("admin/project/2");
        await page.Locator(DeleteOption).ClickAsync();
        await Assertions.Expect(page.Locator(DeleteDialog)).ToBeVisibleAsync();

        await page.Locator(DeleteSubmit).ClickAsync();

        await Assertions.Expect(page.Locator(ReassignError)).ToHaveTextAsync("Please select a project.");
        page.Url.ShouldBe(new Uri(fixture.BaseUrl, "admin/project/2").ToString());
        (await LinesAsync("SELECT ProjectName FROM dbo.Projects WHERE ProjectId = 2;")).ShouldBe(["NullSoft"]);
    }

    /// <summary>The dialog's Cancel closes it and deletes nothing.</summary>
    [Fact]
    [Trait("Item", "P-018")]
    public async Task Cancel_closes_the_delete_dialog_and_deletes_nothing()
    {
        var page = await AdministratorPageAsync();
        await page.GotoAsync("admin/project/2");
        await page.Locator(DeleteOption).ClickAsync();
        await Assertions.Expect(page.Locator(DeleteDialog)).ToBeVisibleAsync();

        await page.Locator($"{DeleteDialog} .modal-footer button.btn-default").ClickAsync();

        await Assertions.Expect(page.Locator(DeleteDialog)).ToBeHiddenAsync();
        page.Url.ShouldBe(new Uri(fixture.BaseUrl, "admin/project/2").ToString());
        (await LinesAsync("SELECT ProjectName FROM dbo.Projects WHERE ProjectId = 2;")).ShouldBe(["NullSoft"]);
    }

    /// <summary>With one project left, its edit page offers no delete.</summary>
    [Fact]
    [Trait("Item", "P-018")]
    public async Task With_one_project_the_edit_page_offers_no_delete()
    {
        await ExecuteAsync("DELETE FROM dbo.Projects WHERE ProjectId = 2;");
        var page = await AdministratorPageAsync();

        await page.GotoAsync("admin/project/1");

        await Assertions.Expect(page.Locator(Name)).ToHaveValueAsync("Default");
        await Assertions.Expect(page.Locator(DeleteOption)).ToHaveCountAsync(0);
    }

    /// <summary>A cell's text, whatever white space the markup puts around it.</summary>
    private static Regex Cell(string text) => new($@"^\s*{Regex.Escape(text)}\s*$");

    /// <summary>NullSoft deleted from its edit page, its tickets moved to Default.</summary>
    private async Task DeleteNullSoftAsync(IPage page)
    {
        await page.GotoAsync("admin/project/2");
        await page.Locator(DeleteOption).ClickAsync();
        await Assertions.Expect(page.Locator(DeleteDialog)).ToBeVisibleAsync();
        await page.Locator(ReassignTo).SelectOptionAsync(new SelectOptionValue { Label = "Default" });
        await page.Locator(DeleteSubmit).ClickAsync();
        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "admin/projects").ToString());
        await Assertions.Expect(page.Locator(Rows)).ToHaveCountAsync(1);
    }

    private Task SelectProjectAsync(int projectId) => ExecuteAsync($"""
        UPDATE dbo.UserSettings SET SelectedProjectId = {projectId} WHERE UserId = N'{AdminId}';
        IF @@ROWCOUNT = 0 INSERT INTO dbo.UserSettings (UserId, SelectedProjectId) VALUES (N'{AdminId}', {projectId});
        """);

    /// <summary>Opens the search until it shows its one result: both index a save in the background (DEV-13). Gives up after 30 seconds.</summary>
    private async Task FoundAsync(IPage page, string path)
    {
        await Eventually.UntilAsync(
            async () =>
            {
                await page.GotoAsync(path);
                await Assertions.Expect(page.Locator(S.SearchLegend)).ToBeVisibleAsync();
                return await page.Locator(S.SearchResults).CountAsync() == 1;
            },
            TimeSpan.FromSeconds(30),
            TimeSpan.FromMilliseconds(500));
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

    private async Task<List<string>> LinesAsync(string sql)
    {
        await using var connection = new SqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await using var reader = await command.ExecuteReaderAsync();
        var lines = new List<string>();
        while (await reader.ReadAsync())
        {
            lines.Add(reader.GetString(0));
        }

        return lines;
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
