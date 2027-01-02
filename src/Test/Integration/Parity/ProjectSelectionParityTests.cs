using Microsoft.Data.SqlClient;
using Microsoft.Playwright;
using Shouldly;

namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// Roadmap item P-009: the project selection. Original: <c>TicketDesk.Web.Client/Controllers/NavigationController.cs</c> (the child
/// action <c>ProjectMenu</c> and <c>ChangeProject</c>), <c>Views/Shared/_ProjectMenu.cshtml</c>, rendered in the signed-in bar of
/// <c>Views/Shared/_Layout.cshtml:127</c>. The demo data has two projects, Default and NullSoft, and no ticket in NullSoft. A project's
/// link of the original becomes a JSON request to the API with the same label and outcome (DEV-7); the port goes back to the page the
/// menu was on, which is always one of its own (DEV-10). Each test starts from no user settings, the same SQL on both.
/// </summary>
[Collection(ParityGroup.Name)]
public sealed class ProjectSelectionParityTests(ParityFixture fixture) : IAsyncLifetime
{
    private const string DemoPassword = "123456";
    private const string Staff = "staff@example.com";

    private ParitySelectors S => fixture.Selectors;

    public Task InitializeAsync() => ExecuteAsync("DELETE FROM dbo.UserSettings;");

    public async Task DisposeAsync()
    {
        await fixture.ClosePagesAsync();
        await ExecuteAsync("DELETE FROM dbo.UserSettings;");
    }

    [Fact]
    [Trait("Item", "P-009")]
    public async Task The_menu_offers_all_projects_then_each_project_by_name_and_names_the_selected_one()
    {
        var page = await SignedInPageAsync(Staff);
        await page.GotoAsync("tickets/opentickets");

        await Assertions.Expect(page.Locator(S.ProjectMenuToggle)).ToHaveTextAsync("All Projects");

        await page.Locator(S.ProjectMenuToggle).ClickAsync();

        await Assertions.Expect(page.Locator(S.ProjectMenuLinks)).ToHaveTextAsync(["All Projects", "Default", "NullSoft"]);
        await Assertions.Expect(page.Locator(S.ProjectMenuLinks).First).ToBeVisibleAsync();
    }

    [Fact]
    [Trait("Item", "P-009")]
    public async Task A_project_chosen_is_kept_and_the_page_it_was_chosen_on_shows_again()
    {
        var page = await SignedInPageAsync(Staff);
        await page.GotoAsync("tickets/opentickets");
        await Assertions.Expect(page.Locator(S.TicketListTotal)).ToHaveTextAsync("of 36");

        await ChooseAsync(page, "NullSoft");

        await Assertions.Expect(page.Locator(S.ProjectMenuToggle)).ToHaveTextAsync("NullSoft");
        await Assertions.Expect(page.Locator(S.TicketListTotal)).ToHaveTextAsync("of 0");
        page.Url.ShouldBe(new Uri(fixture.BaseUrl, "tickets/opentickets").ToString());
        (await SelectedProjectAsync()).ShouldBe("NullSoft");

        await page.GotoAsync("about");
        await Assertions.Expect(page.Locator(S.ProjectMenuToggle)).ToHaveTextAsync("NullSoft");

        await ChooseAsync(page, "All Projects");

        await Assertions.Expect(page.Locator(S.ProjectMenuToggle)).ToHaveTextAsync("All Projects");
        page.Url.ShouldBe(new Uri(fixture.BaseUrl, "about").ToString());
        await Assertions.Expect(page.Locator(S.AboutHeading)).ToBeVisibleAsync();
        (await SelectedProjectAsync()).ShouldBe("All Projects");

        await page.GotoAsync("tickets/opentickets");
        await Assertions.Expect(page.Locator(S.TicketListTotal)).ToHaveTextAsync("of 36");
    }

    [Fact]
    [Trait("Item", "P-009")]
    public async Task With_one_project_the_bar_has_no_project_menu()
    {
        var page = await SignedInPageAsync(Staff);
        await page.GotoAsync("about");
        await Assertions.Expect(page.Locator(S.ProjectMenuToggle)).ToHaveTextAsync("All Projects");

        var nullSoft = await ProjectIdAsync("NullSoft");
        await ExecuteAsync("DELETE FROM dbo.Projects WHERE ProjectName = N'NullSoft';");
        try
        {
            await page.GotoAsync("tickets");

            await Assertions.Expect(page.Locator(S.TicketListActiveMenuLink)).ToHaveTextAsync("Unassigned");
            await Assertions.Expect(page.Locator(S.SignedInBar)).ToBeVisibleAsync();
            await Assertions.Expect(page.Locator(S.ProjectMenuToggle)).ToHaveCountAsync(0);
        }
        finally
        {
            // Back under its own id, as the demo data has it: other parity tests read the projects by id.
            await ExecuteAsync(
                $"SET IDENTITY_INSERT dbo.Projects ON; INSERT INTO dbo.Projects (ProjectId, ProjectName, ProjectDescription) VALUES ({nullSoft}, N'NullSoft', N'NullSoft Rocks'); SET IDENTITY_INSERT dbo.Projects OFF;");
        }
    }

    private async Task<int> ProjectIdAsync(string name)
    {
        await using var connection = new SqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT ProjectId FROM dbo.Projects WHERE ProjectName = @name;";
        command.Parameters.AddWithValue("@name", name);
        return (int)(await command.ExecuteScalarAsync())!;
    }

    private async Task ChooseAsync(IPage page, string project)
    {
        await page.Locator(S.ProjectMenuToggle).ClickAsync();
        await page.Locator(S.ProjectMenuLinks).GetByText(project, new() { Exact = true }).ClickAsync();
    }

    /// <summary>The name of the project the user's settings hold, "All Projects" for 0 or none.</summary>
    private async Task<string> SelectedProjectAsync()
    {
        await using var connection = new SqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT COALESCE(p.ProjectName, N'All Projects') FROM dbo.UserSettings s JOIN dbo.IdentityUsers u ON u.Id = s.UserId LEFT JOIN dbo.Projects p ON p.ProjectId = s.SelectedProjectId WHERE u.UserName = @user;";
        command.Parameters.AddWithValue("@user", Staff);
        return (string)(await command.ExecuteScalarAsync())!;
    }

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

    private async Task ExecuteAsync(string sql)
    {
        await using var connection = new SqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }
}
