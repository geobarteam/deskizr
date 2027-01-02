using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.Playwright;
using Shouldly;

namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// Roadmap item P-019: the application settings. Original: <c>TicketDesk.Web.Client/Controllers/ApplicationSettingsController.cs</c>
/// (<c>/admin/application-settings</c>, administrators only), <c>Views/ApplicationSettings/Index.cshtml</c> and
/// <c>Scripts/ticketdesk/application-settings.js</c> (select2 on the three lists and the default roles). The form posts JSON to the API on
/// the port (DEV-7); the default logon domain field is not on the port (DEV-8), and no test reads it. The select2 widgets differ in markup
/// (select2 3 on the original, 4 on the port), so their selectors are each application's own. The default roles are listed in the order of
/// the roles' random keys on both, so their options are compared as a set. Each test puts back the demo data's settings, with the same SQL
/// on both.
/// </summary>
[Collection(ParityGroup.Name)]
public sealed class ApplicationSettingsParityTests(ParityFixture fixture) : IAsyncLifetime
{
    private const string DemoPassword = "123456";
    private const string Save = "main button.btn-success";

    private const string RestoreSql = """
        UPDATE dbo.ApplicationSettings SET
            PermissionsSettingsJson = N'{"AllowInternalUsersToEditPriority":false,"AllowInternalUsersToEditTags":true,"AllowInternalUsersToSetAssigned":false,"AllowInternalUsersToSetOwner":false}',
            SelectListSettingsJson = N'{"CategoryList":["Software","Hardware","Network"],"PriorityList":["High","Medium","Low"],"TicketTypesList":["Problem","Question","Request"]}',
            SecuritySettingsJson = N'{"DefaultNewUserRoles":["TdPendingUsers"],"DefaultLogonDomain":null}',
            ClientSettingsJson = N'{"Settings":{}}'
        WHERE ApplicationName = N'TicketDesk';
        """;

    private ParitySelectors S => fixture.Selectors;

    public Task InitializeAsync() => ExecuteAsync(RestoreSql);

    public async Task DisposeAsync()
    {
        await fixture.ClosePagesAsync();
        await ExecuteAsync(RestoreSql);
    }

    /// <summary>
    /// The administrator menu's "Application Settings" opens the form with the stored settings: the four permissions, the text editor,
    /// the three lists, and the default roles, Pending Approval among them and not removable.
    /// </summary>
    [Fact]
    [Trait("Item", "P-019")]
    public async Task The_page_shows_the_stored_settings()
    {
        var page = await AdministratorPageAsync();

        await page.Locator(S.AdminMenuToggle).ClickAsync();
        await page.Locator(S.AdminMenuLinks).GetByText("Application Settings", new() { Exact = true }).ClickAsync();

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "admin/application-settings").ToString());
        await Assertions.Expect(page).ToHaveTitleAsync(new Regex("Application Settings"));
        await Assertions.Expect(page.Locator("main legend")).ToHaveTextAsync(new Regex(@"^\s*Application settings\s*$"));
        await Assertions.Expect(page.Locator("main h2.panel-title")).ToHaveTextAsync(["Global permissions", "General settings", "List settings", "Security settings"]);
        await Assertions.Expect(page.Locator("#Permissions_AllowInternalUsersToEditPriority")).Not.ToBeCheckedAsync();
        await Assertions.Expect(page.Locator("#Permissions_AllowInternalUsersToEditTags")).ToBeCheckedAsync();
        await Assertions.Expect(page.Locator("#Permissions_AllowInternalUsersToSetOwner")).Not.ToBeCheckedAsync();
        await Assertions.Expect(page.Locator("#Permissions_AllowInternalUsersToSetAssigned")).Not.ToBeCheckedAsync();
        await Assertions.Expect(page.Locator("main label.checkbox-inline")).ToHaveTextAsync(
        [
            new Regex(@"^\s*Allow users to edit priority\?\s*$"),
            new Regex(@"^\s*Allow users to edit tags\?\s*$"),
            new Regex(@"^\s*Allow internal users to set or change the ticket owner\?\s*$"),
            new Regex(@"^\s*Allow internal users to set the assigned to field \(new ticket creation only\)\?\s*$"),
            new Regex(@"^\s*Summernote \(HTML Editor\)\s*$"),
            new Regex(@"^\s*Pagedown \(Markdown Editor\)\s*$"),
        ]);
        await Assertions.Expect(page.Locator("#IsSummernote")).ToBeCheckedAsync();
        await Assertions.Expect(page.Locator("#IsPagedown")).Not.ToBeCheckedAsync();
        await Assertions.Expect(page.Locator(Choices("tickettypes"))).ToHaveTextAsync(["Problem", "Question", "Request"]);
        await Assertions.Expect(page.Locator(Choices("categories"))).ToHaveTextAsync(["Software", "Hardware", "Network"]);
        await Assertions.Expect(page.Locator(Choices("priorities"))).ToHaveTextAsync(["High", "Medium", "Low"]);
        await Assertions.Expect(page.Locator(Choices("defaultroles"))).ToHaveTextAsync(["Pending Approval"]);
        await Assertions.Expect(page.Locator($"{ChoiceItems("defaultroles")} {S.SettingsChoiceRemove}")).ToHaveCountAsync(0);
        (await page.Locator("#defaultroles option").AllTextContentsAsync()).Select(text => text.Trim()).Order(StringComparer.Ordinal)
            .ShouldBe(["Administrator", "Help Desk Staff", "Internal User", "Pending Approval"]);
    }

    /// <summary>
    /// A save stores every part of the form (a permission, the editor, a list with an entry removed and one added, a role added beside
    /// Pending Approval) and shows the page again with what was saved.
    /// </summary>
    [Fact]
    [Trait("Item", "P-019")]
    public async Task A_save_stores_the_settings_and_shows_the_page_again()
    {
        var page = await AdministratorPageAsync();
        await page.GotoAsync("admin/application-settings");
        await Assertions.Expect(page.Locator(Choices("categories"))).ToHaveTextAsync(["Software", "Hardware", "Network"]);

        await page.Locator("#Permissions_AllowInternalUsersToEditPriority").CheckAsync();
        await page.Locator("#Permissions_AllowInternalUsersToEditTags").UncheckAsync();
        await page.Locator("#IsPagedown").CheckAsync();
        await page.Locator(ChoiceItems("categories")).Filter(new() { HasText = "Network" }).Locator(S.SettingsChoiceRemove).ClickAsync();
        await page.Locator(Input("categories")).PressSequentiallyAsync("Billing,");
        await Assertions.Expect(page.Locator(Choices("categories"))).ToHaveTextAsync(["Software", "Hardware", "Billing"]);
        await page.Locator(Input("defaultroles")).PressSequentiallyAsync("Help");
        await page.Keyboard.PressAsync("Enter");
        await Assertions.Expect(page.Locator(Choices("defaultroles"))).ToHaveCountAsync(2);
        (await page.Locator(Choices("defaultroles")).AllTextContentsAsync()).Select(text => text.Trim()).Order(StringComparer.Ordinal)
            .ShouldBe(["Help Desk Staff", "Pending Approval"]);

        await page.Locator(Save).ClickAsync();

        await Assertions.Expect(page.Locator("#IsPagedown")).ToBeCheckedAsync();
        await Assertions.Expect(page.Locator("#Permissions_AllowInternalUsersToEditPriority")).ToBeCheckedAsync();
        await Assertions.Expect(page.Locator("#Permissions_AllowInternalUsersToEditTags")).Not.ToBeCheckedAsync();
        await Assertions.Expect(page.Locator(Choices("categories"))).ToHaveTextAsync(["Software", "Hardware", "Billing"]);
        await Assertions.Expect(page.Locator(Choices("priorities"))).ToHaveTextAsync(["High", "Medium", "Low"]);
        page.Url.ShouldBe(new Uri(fixture.BaseUrl, "admin/application-settings").ToString());
        await SavedAsync();
        (await LinesAsync("""
            SELECT JSON_VALUE(PermissionsSettingsJson, '$.AllowInternalUsersToEditPriority') + N'|' + JSON_VALUE(PermissionsSettingsJson, '$.AllowInternalUsersToEditTags')
                + N'|' + JSON_VALUE(PermissionsSettingsJson, '$.AllowInternalUsersToSetAssigned') + N'|' + JSON_VALUE(PermissionsSettingsJson, '$.AllowInternalUsersToSetOwner')
                + N'|' + JSON_VALUE(ClientSettingsJson, '$.Settings.DefaultTextEditorType')
            FROM dbo.ApplicationSettings WHERE ApplicationName = N'TicketDesk';
            """)).ShouldBe(["true|false|false|false|pagedown"]);
        (await LinesAsync(ListSql("SelectListSettingsJson", "$.CategoryList"))).ShouldBe(["Software", "Hardware", "Billing"]);
        (await LinesAsync(ListSql("SelectListSettingsJson", "$.TicketTypesList"))).ShouldBe(["Problem", "Question", "Request"]);
        (await LinesAsync(ListSql("SecuritySettingsJson", "$.DefaultNewUserRoles"))).Order(StringComparer.Ordinal).ShouldBe(["TdHelpDeskUsers", "TdPendingUsers"]);
    }

    private static string ListSql(string column, string path) => string.Create(
        CultureInfo.InvariantCulture,
        $"SELECT [value] FROM OPENJSON((SELECT {column} FROM dbo.ApplicationSettings WHERE ApplicationName = N'TicketDesk'), '{path}') ORDER BY CAST([key] AS int);");

    /// <summary>
    /// Waits until the save reached the database: the port shows the form's new state before the API answers, so the page alone does not
    /// say when the row is written; the original's post has answered by the time its page shows.
    /// </summary>
    private async Task SavedAsync()
    {
        const string Editor = "SELECT COALESCE(JSON_VALUE(ClientSettingsJson, '$.Settings.DefaultTextEditorType'), N'') FROM dbo.ApplicationSettings WHERE ApplicationName = N'TicketDesk';";
        await Eventually.UntilAsync(async () => !(await LinesAsync(Editor)).SequenceEqual([string.Empty]), TimeSpan.FromSeconds(30), TimeSpan.FromMilliseconds(200));
    }

    private string Choices(string id) => string.Format(CultureInfo.InvariantCulture, S.SettingsChoiceTexts, id);

    private string ChoiceItems(string id) => string.Format(CultureInfo.InvariantCulture, S.SettingsChoices, id);

    private string Input(string id) => string.Format(CultureInfo.InvariantCulture, S.SettingsInput, id);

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
