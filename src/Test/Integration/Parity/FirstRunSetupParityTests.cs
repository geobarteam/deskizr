using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.Playwright;
using Shouldly;

namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// Roadmap item P-024: the first-run setup, on both applications started on the empty database (roadmap Q-4). Every page goes to
/// <c>/first-run-setup</c> (<c>Infrastructure/DbSetupFilter.cs</c>), which shows the database state (<c>Views/FirstRunSetup/_DatabaseInfo.cshtml</c>)
/// and the Create Database form (<c>_NewDatabase.cshtml</c>); create-database makes the schema, the administrator in TdAdministrators, their
/// e-mail notification destination and the push notification settings (<c>Controllers/FirstRunSetupController.cs:168-240</c>), then the page
/// says the database is ready and shows Setup Complete (<c>_SetupCompleteInfo.cshtml</c>); the administrator signs in. One test, since
/// create-database ends the empty first state the rest of the run would need.
/// </summary>
[Collection(EmptyDatabaseParityGroup.Name)]
public sealed class FirstRunSetupParityTests(EmptyDatabaseParityFixture fixture) : IAsyncLifetime
{
    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => fixture.ClosePagesAsync();

    private const string Email = "owner@example.com";
    private const string Password = "Setup-Pass1";
    private const string DisplayName = "Site Owner";

    [Fact]
    [Trait("Item", "P-024")]
    public async Task Every_page_goes_to_setup_until_create_database_makes_the_administrator()
    {
        var page = await fixture.NewPageAsync();

        foreach (var address in new[] { string.Empty, "tickets" })
        {
            await page.GotoAsync(address);
            await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "first-run-setup").ToString());
        }

        await Assertions.Expect(page).ToHaveTitleAsync("First Run Setup");
        await Assertions.Expect(page.Locator(SetupPage.Heading)).ToHaveTextAsync("TicketDesk - First-Run Setup");
        await Assertions.Expect(page.Locator(SetupPage.PanelHeadings)).ToHaveTextAsync([Exactly("Application Insights Info"), Exactly("Database Configuration"), Exactly("Create Database")]);
        var server = new SqlConnectionStringBuilder(fixture.DatabaseConnectionString);
        await Assertions.Expect(page.Locator(SetupPage.RowLabels)).ToHaveTextAsync(
            [Exactly("Application Insights"), Exactly("Server Type"), Exactly("Server Name"), Exactly("Database Name"), Exactly("Database Type")]);
        await Assertions.Expect(page.Locator(SetupPage.RowValues)).ToHaveTextAsync(
            [Exactly("Disabled"), Exactly($"LocalDb - {await EditionAsync()}"), Exactly(server.DataSource.Split('\\')[0]), Exactly(server.InitialCatalog), Exactly("SQL Catalog")]);
        await Assertions.Expect(page.Locator(SetupPage.ReadyFooter)).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator(SetupPage.FormAlert)).ToHaveTextAsync(Exactly("Enter credentials for the initial administrator user account."));

        await page.Locator(SetupPage.Email).FillAsync(Email);
        await page.Locator(SetupPage.Password).FillAsync(Password);
        await page.Locator(SetupPage.DisplayName).FillAsync(DisplayName);
        await page.GetByRole(AriaRole.Button, new() { Name = "Create Database" }).ClickAsync();

        await Assertions.Expect(page.Locator(SetupPage.ReadyFooter)).ToHaveTextAsync(Exactly("Your database is configured and ready to use!"), new() { Timeout = 120_000 });
        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "first-run-setup").ToString());
        await Assertions.Expect(page.Locator(SetupPage.PanelHeadings)).ToHaveTextAsync([Exactly("Application Insights Info"), Exactly("Database Configuration"), Exactly("Setup Complete")]);
        await Assertions.Expect(page.Locator(SetupPage.Email)).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator(SetupPage.CompleteParagraphs)).ToHaveTextAsync(
        [
            Exactly("Your TicketDesk instance appears to be all setup and ready to use."),
            new Regex(@"^\s*For your security, please disable this first-run-setup utility\.\s*Open web\.config from the root of the application in a text editor\..*ticketdesk:SetupEnabled to false\..*Azure Management Portal\.\s*$", RegexOptions.Singleline),
        ]);

        (await LinesAsync("""
            SELECT u.UserName + '|' + u.Email + '|' + u.DisplayName + '|' + r.Name
            FROM dbo.IdentityUsers u JOIN dbo.IdentityUserRoles ur ON ur.UserId = u.Id JOIN dbo.IdentityRoles r ON r.Id = ur.RoleId
            """)).ShouldBe([$"{Email}|{Email}|{DisplayName}|TdAdministrators"]);
        (await LinesAsync("SELECT Name FROM dbo.IdentityRoles ORDER BY Name")).ShouldBe(["TdAdministrators", "TdHelpDeskUsers", "TdInternalUsers", "TdPendingUsers"]);
        (await LinesAsync("""
            SELECT CAST(s.IsEnabled AS char(1)) + '|' + d.SubscriberName + '|' + d.DestinationAddress + '|' + d.DestinationType
            FROM notifications.SubscriberPushNotificationSettings s
            JOIN notifications.PushNotificationDestinations d ON d.SubscriberId = s.SubscriberId
            JOIN dbo.IdentityUsers u ON u.Id = s.SubscriberId
            """)).ShouldBe([$"1|{DisplayName}|{Email}|email"]);
        (await LinesAsync("SELECT ApplicationName FROM notifications.ApplicationPushNotificationSettings")).ShouldBe(["TicketDesk"]);
        (await LinesAsync("SELECT CAST(ProjectId AS varchar(10)) + '|' + ProjectName FROM dbo.Projects")).ShouldBe(["1|Default"]);
        (await LinesAsync("SELECT CAST(COUNT(*) AS varchar(10)) FROM dbo.Tickets")).ShouldBe(["0"]);

        await page.GetByRole(AriaRole.Link, new() { Name = "Go to TicketDesk" }).ClickAsync();
        await Assertions.Expect(page).ToHaveURLAsync(fixture.BaseUrl.ToString());
        await page.GotoAsync("user/sign-in");
        await page.Locator(fixture.Selectors.SignInUserNameOrEmail).FillAsync(Email);
        await page.Locator(fixture.Selectors.SignInPassword).FillAsync(Password);
        await page.Locator(fixture.Selectors.SignInSubmit).ClickAsync();
        await Assertions.Expect(page.Locator(fixture.Selectors.AdminMenuToggle)).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator(fixture.Selectors.UserMenuToggle)).ToContainTextAsync(DisplayName);
    }

    /// <summary>The text alone, whatever the white space around it and between its words (the original's views break lines inside a cell).</summary>
    private static Regex Exactly(string text) => new($@"^\s*{Regex.Escape(text).Replace(@"\ ", @"\s+", StringComparison.Ordinal)}\s*$");

    /// <summary>The edition of the application's SQL Server, as the original reads it (<c>SystemInfoViewModel.cs</c>: <c>SERVERPROPERTY('Edition')</c>).</summary>
    private async Task<string> EditionAsync()
    {
        var master = new SqlConnectionStringBuilder(fixture.DatabaseConnectionString) { InitialCatalog = "master" };
        await using var connection = new SqlConnection(master.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT CAST(SERVERPROPERTY('Edition') AS nvarchar(128))";
        return (string)(await command.ExecuteScalarAsync())!;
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

    /// <summary>The setup page's markup, the same on both: the original's Bootstrap panels, which the port's page keeps.</summary>
    private static class SetupPage
    {
        public const string Heading = "h1";
        public const string PanelHeadings = ".panel > .panel-heading";
        public const string RowLabels = ".panel-body > .row > .col-sm-3";
        public const string RowValues = ".panel-body > .row > .col-sm-8";
        public const string ReadyFooter = ".panel-footer.text-success";
        public const string FormAlert = "form .alert-warning";
        public const string CompleteParagraphs = ".panel-success .panel-body > p";
        public const string Email = "#Email";
        public const string Password = "#Password";
        public const string DisplayName = "#DisplayName";
    }
}
