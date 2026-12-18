using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Deskizr.Contracts.Tickets;
using Deskizr.Contracts.Users;
using Microsoft.AspNetCore.Mvc.Testing;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// Roadmap item P-009 on the API, through its real entry point and container on a real database the demo data was seeded into: the
/// project menu and the choice of a project (<c>TicketDesk.Web.Client/Controllers/NavigationController.cs</c>,
/// <c>Models/Extensions/ProjectExtensions.cs</c>). The in-process twin of <c>ProjectSelectionParityTests</c>, for the mutation check.
/// Every test starts from no user settings.
/// </summary>
public sealed class TicketDeskProjectSelectionApiTests(ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskProjectSelectionApiTests> api)
    : IClassFixture<ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskProjectSelectionApiTests>>, IAsyncLifetime
{
    private const string Staff = "staff@example.com";
    private const string Regular = "user@example.com";
    private const string StaffId = "72bdddfb-805a-4883-94b9-aa494f5f52dc";

    private WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program>? _host;

    private WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program> Host => _host!;

    public async Task InitializeAsync()
    {
        _host = api.WithWebHostBuilder(builder => builder.UseSetting("TicketDesk:DemoModeEnabled", "true"));
        _ = _host.Server; // The start seeds the demo data: the two projects and the demo users.
        await SeedDatabase.ExecuteAsync(api, "DELETE FROM dbo.UserSettings;");
    }

    public async Task DisposeAsync()
    {
        if (_host is not null)
        {
            await _host.DisposeAsync();
        }
    }

    [Fact]
    [Trait("Item", "P-009")]
    public async Task The_menu_lists_the_projects_by_name_and_all_projects_selected_at_first()
    {
        using var client = await SignedInClientAsync(Staff);

        var menu = await GetMenuAsync(client);

        menu.SelectedProjectId.ShouldBe(0);
        menu.Projects.Select(project => project.ProjectName).ShouldBe(["Default", "NullSoft"]);
        menu.Projects.Select(project => project.ProjectId).ShouldBe([await ProjectIdAsync("Default"), await ProjectIdAsync("NullSoft")]);
    }

    [Fact]
    [Trait("Item", "P-009")]
    public async Task A_project_chosen_is_kept_and_all_projects_again()
    {
        using var client = await SignedInClientAsync(Staff);
        var nullSoft = await ProjectIdAsync("NullSoft");

        await ChangeAsync(client, nullSoft);

        (await GetMenuAsync(client)).SelectedProjectId.ShouldBe(nullSoft);
        (await GetListTotalAsync(client)).ShouldBe(0);

        await ChangeAsync(client, 0);

        (await GetMenuAsync(client)).SelectedProjectId.ShouldBe(0);
        (await GetListTotalAsync(client)).ShouldBe(36);
    }

    [Fact]
    [Trait("Item", "P-009")]
    public async Task A_project_that_does_not_exist_changes_nothing()
    {
        using var client = await SignedInClientAsync(Staff);
        var nullSoft = await ProjectIdAsync("NullSoft");
        await ChangeAsync(client, nullSoft);

        await ChangeAsync(client, 999999);

        (await GetMenuAsync(client)).SelectedProjectId.ShouldBe(nullSoft);
    }

    [Fact]
    [Trait("Item", "P-009")]
    public async Task A_selected_project_that_no_longer_exists_shows_all_projects_selected()
    {
        await SeedDatabase.ExecuteAsync(api, $"INSERT INTO dbo.UserSettings (UserId, ListSettingsJson, SelectedProjectId) VALUES (N'{StaffId}', NULL, 999999);");
        using var client = await SignedInClientAsync(Staff);

        (await GetMenuAsync(client)).SelectedProjectId.ShouldBe(0);
    }

    [Fact]
    [Trait("Item", "P-009")]
    public async Task With_one_project_the_menu_has_no_project()
    {
        var nullSoft = await ProjectIdAsync("NullSoft");
        await SeedDatabase.ExecuteAsync(api, "DELETE FROM dbo.Projects WHERE ProjectName = N'NullSoft';");
        try
        {
            using var client = await SignedInClientAsync(Regular);

            (await GetMenuAsync(client)).Projects.ShouldBeEmpty();
        }
        finally
        {
            await SeedDatabase.ExecuteAsync(api,
                $"SET IDENTITY_INSERT dbo.Projects ON; INSERT INTO dbo.Projects (ProjectId, ProjectName, ProjectDescription) VALUES ({nullSoft}, N'NullSoft', N'NullSoft Rocks'); SET IDENTITY_INSERT dbo.Projects OFF;");
        }
    }

    private static async Task<ProjectMenuDto> GetMenuAsync(HttpClient client)
    {
        using var response = await client.GetAsync("/api/navigation/project-menu");
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<ProjectMenuDto>())!;
    }

    private static async Task ChangeAsync(HttpClient client, int projectId)
    {
        using var response = await client.PostAsJsonAsync("/api/navigation/change-project", new ChangeProject(projectId));
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    private static async Task<int> GetListTotalAsync(HttpClient client)
    {
        using var response = await client.GetAsync("/api/tickets/list?listName=opentickets&page=1");
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<TicketListDto>())!.TotalItemCount;
    }

    private async Task<int> ProjectIdAsync(string name) =>
        int.Parse(
            (await SeedDatabase.LinesAsync(api, $"SELECT CONVERT(nvarchar(10), ProjectId) FROM dbo.Projects WHERE ProjectName = N'{name}';")).Single(),
            System.Globalization.CultureInfo.InvariantCulture);

    private async Task<HttpClient> SignedInClientAsync(string userName)
    {
        using var anonymous = Host.CreateClient();
        using var signIn = await anonymous.PostAsJsonAsync("/api/auth/sign-in", new SignIn { UserNameOrEmail = userName, Password = "123456" });
        signIn.EnsureSuccessStatusCode();
        var client = Host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", (await signIn.Content.ReadFromJsonAsync<SessionDto>())!.Token);
        return client;
    }
}
