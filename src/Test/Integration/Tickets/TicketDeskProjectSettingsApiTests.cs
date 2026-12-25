using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Contracts.Tickets;
using Deskizr.Contracts.Users;
using Microsoft.AspNetCore.Mvc.Testing;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// Roadmap item P-018 on the API, through its real entry point and container on a real database the demo data was seeded into: the
/// project administration (<c>TicketDesk.Web.Client/Controllers/ProjectSettingsController.cs</c>), for administrators only, its form posts
/// JSON requests (DEV-7). The in-process twin of <c>ProjectSettingsParityTests</c>, for the mutation check. Every test starts from the demo
/// data's two projects, Default with every ticket and NullSoft with none.
/// </summary>
public sealed class TicketDeskProjectSettingsApiTests(ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskProjectSettingsApiTests> api)
    : IClassFixture<ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskProjectSettingsApiTests>>, IAsyncLifetime
{
    private const string Admin = "admin@example.com";

    private const string RestoreSql = """
        DELETE FROM dbo.TicketEventNotifications;
        DELETE FROM dbo.TicketEvents WHERE ForActivity NOT IN (32768, 65536);
        DELETE FROM dbo.TicketSubscribers;
        DELETE FROM dbo.UserSettings;
        DELETE FROM dbo.Projects WHERE ProjectName NOT IN (N'Default', N'NullSoft');
        IF NOT EXISTS (SELECT 1 FROM dbo.Projects WHERE ProjectName = N'NullSoft') INSERT INTO dbo.Projects (ProjectName, ProjectDescription) VALUES (N'NullSoft', N'NullSoft Rocks');
        """;

    private WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program>? _host;

    private WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program> Host => _host!;

    public async Task InitializeAsync()
    {
        _host = api.WithWebHostBuilder(builder => builder.UseSetting("TicketDesk:DemoModeEnabled", "true"));
        _ = _host.Server; // The start seeds the demo data: the two projects, the tickets and the demo users.
        await SeedDatabase.ExecuteAsync(api, RestoreSql);
    }

    public async Task DisposeAsync()
    {
        await SeedDatabase.ExecuteAsync(api, RestoreSql);
        if (_host is not null)
        {
            await _host.DisposeAsync();
        }
    }

    [Fact]
    [Trait("Item", "P-018")]
    public async Task The_list_shows_every_project_by_id_with_its_number_of_tickets()
    {
        using var client = await SignedInClientAsync(Admin);
        await SeedDatabase.ExecuteAsync(api, "INSERT INTO dbo.Projects (ProjectName, ProjectDescription) VALUES (N'Alpha', NULL);");

        var projects = await client.GetFromJsonAsync<ProjectListItemDto[]>("/api/admin/projects");

        projects!.Select(project => $"{project.ProjectId}|{project.ProjectName}|{project.ProjectDescription}|{project.NumberOfTickets}").ShouldBe([
            $"{await ProjectIdAsync("Default")}|Default|Default project|37",
            $"{await ProjectIdAsync("NullSoft")}|NullSoft|NullSoft Rocks|0",
            $"{await ProjectIdAsync("Alpha")}|Alpha||0"]);
    }

    [Fact]
    [Trait("Item", "P-018")]
    public async Task A_new_project_is_created()
    {
        using var client = await SignedInClientAsync(Admin);

        using var response = await client.PostAsJsonAsync("/api/admin/projects", new ProjectForm { ProjectName = "Alpha", ProjectDescription = "The alpha project" });

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await SeedDatabase.LinesAsync(api, "SELECT ProjectName + N'|' + ProjectDescription FROM dbo.Projects WHERE ProjectName = N'Alpha';")).ShouldBe(["Alpha|The alpha project"]);
    }

    [Theory]
    [Trait("Item", "P-018")]
    [InlineData("", "The Project Name field is required.")]
    [InlineData("A name of one hundred and one characters, which is one more than the original's project name may hold, so it is refused", "The field Project Name must be a string with a maximum length of 100.")]
    public async Task A_new_project_with_a_name_the_form_refuses_is_not_created(string name, string message)
    {
        using var client = await SignedInClientAsync(Admin);

        using var response = await client.PostAsJsonAsync("/api/admin/projects", new ProjectForm { ProjectName = name });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).ShouldContain(message);
        (await SeedDatabase.LinesAsync(api, "SELECT CONVERT(nvarchar(10), COUNT(*)) FROM dbo.Projects;")).ShouldBe(["2"]);
    }

    [Fact]
    [Trait("Item", "P-018")]
    public async Task The_edit_page_offers_the_delete_and_the_other_projects_while_another_exists()
    {
        using var client = await SignedInClientAsync(Admin);
        var nullSoft = await ProjectIdAsync("NullSoft");
        await SeedDatabase.ExecuteAsync(api, "INSERT INTO dbo.Projects (ProjectName, ProjectDescription) VALUES (N'Alpha', NULL);");

        var edit = await client.GetFromJsonAsync<ProjectEditDto>($"/api/admin/projects/{nullSoft}");

        edit!.Project.ShouldBe(new ProjectDetailsDto(nullSoft, "NullSoft", "NullSoft Rocks"));
        edit.EnableDelete.ShouldBeTrue();
        edit.ReassignList.ShouldBe([new ProjectMenuItemDto(await ProjectIdAsync("Default"), "Default"), new ProjectMenuItemDto(await ProjectIdAsync("Alpha"), "Alpha")]);
    }

    [Fact]
    [Trait("Item", "P-018")]
    public async Task With_one_project_the_edit_page_offers_no_delete()
    {
        using var client = await SignedInClientAsync(Admin);
        await SeedDatabase.ExecuteAsync(api, "DELETE FROM dbo.Projects WHERE ProjectName = N'NullSoft';");

        var edit = await client.GetFromJsonAsync<ProjectEditDto>($"/api/admin/projects/{await ProjectIdAsync("Default")}");

        edit!.Project!.ProjectName.ShouldBe("Default");
        edit.EnableDelete.ShouldBeFalse();
        edit.ReassignList.ShouldBeEmpty();
    }

    [Fact]
    [Trait("Item", "P-018")]
    public async Task The_edit_page_of_a_project_that_does_not_exist_has_no_project()
    {
        using var client = await SignedInClientAsync(Admin);

        var edit = await client.GetFromJsonAsync<ProjectEditDto>("/api/admin/projects/9999");

        edit!.Project.ShouldBeNull();
    }

    /// <summary>A change is saved; a save that changes nothing (a description emptied that was already empty included) saves nothing.</summary>
    [Fact]
    [Trait("Item", "P-018")]
    public async Task A_change_is_saved_and_a_save_without_change_is_not()
    {
        using var client = await SignedInClientAsync(Admin);
        await SeedDatabase.ExecuteAsync(api, "INSERT INTO dbo.Projects (ProjectName, ProjectDescription) VALUES (N'Alpha', NULL);");
        var alpha = await ProjectIdAsync("Alpha");

        (await UpdateAsync(client, alpha, "Alpha", "")).ShouldBe(new ProjectSavedDto(false));
        (await UpdateAsync(client, alpha, "Alpha", "The alpha project")).ShouldBe(new ProjectSavedDto(true));
        (await UpdateAsync(client, alpha, "Alpha", "The alpha project")).ShouldBe(new ProjectSavedDto(false));
        (await UpdateAsync(client, alpha, "Alpha Two", "The alpha project")).ShouldBe(new ProjectSavedDto(true));
        (await UpdateAsync(client, alpha, "Alpha Two", " ")).ShouldBe(new ProjectSavedDto(true));

        (await SeedDatabase.LinesAsync(api, $"SELECT ProjectName + N'|' + COALESCE(ProjectDescription, N'(null)') FROM dbo.Projects WHERE ProjectId = {alpha};")).ShouldBe(["Alpha Two|(null)"]);
    }

    [Fact]
    [Trait("Item", "P-018")]
    public async Task A_change_is_refused_without_a_name_or_for_a_project_that_does_not_exist()
    {
        using var client = await SignedInClientAsync(Admin);

        using var invalid = await client.PostAsJsonAsync($"/api/admin/projects/{await ProjectIdAsync("NullSoft")}", new ProjectForm { ProjectName = " " });
        using var missing = await client.PostAsJsonAsync("/api/admin/projects/9999", new ProjectForm { ProjectName = "Alpha" });

        invalid.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        missing.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await SeedDatabase.LinesAsync(api, "SELECT ProjectName FROM dbo.Projects ORDER BY ProjectId;")).ShouldBe(["Default", "NullSoft"]);
    }

    [Fact]
    [Trait("Item", "P-018")]
    public async Task A_delete_moves_the_projects_tickets_to_the_chosen_project_and_removes_it()
    {
        using var client = await SignedInClientAsync(Admin);
        var nullSoft = await ProjectIdAsync("NullSoft");
        var defaultId = await ProjectIdAsync("Default");
        await SeedDatabase.ExecuteAsync(api, $"UPDATE dbo.Tickets SET ProjectId = {nullSoft} WHERE TicketId IN (SELECT TOP 2 TicketId FROM dbo.Tickets ORDER BY TicketId);");

        (await DeleteAsync(client, nullSoft, defaultId)).ShouldBe(new ProjectDeletedDto(true));

        (await SeedDatabase.LinesAsync(api, $"SELECT ProjectName + N'|' + CONVERT(nvarchar(10), (SELECT COUNT(*) FROM dbo.Tickets t WHERE t.ProjectId = p.ProjectId)) FROM dbo.Projects p;"))
            .ShouldBe(["Default|37"]);
    }

    /// <summary>
    /// Roadmap Q-12: the original's save marks every ticket the delete moves (<c>TdDomainContext.cs:286-353</c>, <c>Ticket.cs:295-309</c>):
    /// last updated by the administrator at that moment, in the server's own time, its owner and its assignee subscribed, each once. Ticket 1
    /// has no assignee and a watcher, ticket 2's owner is subscribed already, ticket 3's owner is its assignee, ticket 4 is not moved. The
    /// status stays, and no event and no notification is written.
    /// </summary>
    [Fact]
    [Trait("Item", "P-018")]
    public async Task A_delete_marks_the_tickets_it_moves_updated_and_subscribes_their_owner_and_assignee()
    {
        api.Clock.Advance(TimeSpan.FromDays(1)); // The delete comes after the seeded updates.
        using var client = await SignedInClientAsync(Admin);
        var nullSoft = await ProjectIdAsync("NullSoft");
        var defaultId = await ProjectIdAsync("Default");
        await SeedDatabase.ExecuteAsync(api, $"""
            UPDATE dbo.Tickets SET ProjectId = {nullSoft} WHERE TicketId IN (1, 2, 3);
            INSERT INTO dbo.TicketSubscribers (TicketId, SubscriberId) VALUES (1, N'{DemoData.StaffUser}'), (2, N'{DemoData.RegularUser}');
            """);
        const string updatesSql = "SELECT CONCAT(TicketId, N'|', LastUpdateBy, N'|', FORMAT(LastUpdateDate, N'yyyy-MM-dd HH:mm:ss zzz', N'en-US'), N'|', CurrentStatusSetBy) FROM dbo.Tickets WHERE TicketId <= 4 ORDER BY TicketId;";
        var ticketNotMoved = (await SeedDatabase.LinesAsync(api, updatesSql))[3];

        await DeleteAsync(client, nullSoft, defaultId);

        var updated = $"{DemoData.AdminUser}|{api.Clock.Now.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss zzz", CultureInfo.InvariantCulture)}|{DemoData.StaffUser}";
        (await SeedDatabase.LinesAsync(api, updatesSql)).ShouldBe([$"1|{updated}", $"2|{updated}", $"3|{updated}", ticketNotMoved]);
        (await SeedDatabase.LinesAsync(api, "SELECT CONCAT(TicketId, N'|', SubscriberId) FROM dbo.TicketSubscribers ORDER BY TicketId, SubscriberId;"))
            .ShouldBe([$"1|{DemoData.RegularUser}", $"1|{DemoData.StaffUser}", $"2|{DemoData.RegularUser}", $"2|{DemoData.AdminUser}", $"3|{DemoData.AdminUser}"]);
        (await SeedDatabase.LinesAsync(api, "SELECT CONCAT((SELECT COUNT(*) FROM dbo.TicketEvents), N'|', (SELECT COUNT(*) FROM dbo.TicketEventNotifications));")).ShouldBe(["37|0"]);
    }

    /// <summary>The users who had the deleted project selected have all projects selected after it (<c>TdDomainContext.cs:294-307</c>); the others keep theirs.</summary>
    [Fact]
    [Trait("Item", "P-018")]
    public async Task A_delete_clears_the_selection_of_the_users_who_had_the_project_selected()
    {
        using var client = await SignedInClientAsync(Admin);
        var nullSoft = await ProjectIdAsync("NullSoft");
        var defaultId = await ProjectIdAsync("Default");
        await SeedDatabase.ExecuteAsync(api, $"INSERT INTO dbo.UserSettings (UserId, SelectedProjectId) VALUES (N'{DemoData.StaffUser}', {nullSoft}), (N'{DemoData.RegularUser}', {defaultId});");

        await DeleteAsync(client, nullSoft, defaultId);

        (await SeedDatabase.LinesAsync(api, "SELECT CONCAT(UserId, N'|', SelectedProjectId) FROM dbo.UserSettings ORDER BY SelectedProjectId;"))
            .ShouldBe([$"{DemoData.StaffUser}|0", $"{DemoData.RegularUser}|{defaultId}"]);
    }

    /// <summary>
    /// The tickets a delete moves are indexed again after its save (<c>App_Start/Startup.Search.cs:35-61</c>): a search in the project they
    /// moved to finds them, where the index still held the project deleted.
    /// </summary>
    [Fact]
    [Trait("Item", "P-018")]
    public async Task A_ticket_a_delete_moved_is_found_by_a_search_in_the_project_it_moved_to()
    {
        api.Clock.Advance(TimeSpan.FromDays(1)); // The comment comes after the seeded events.
        using var client = await SignedInClientAsync(Admin);
        var nullSoft = await ProjectIdAsync("NullSoft");
        var defaultId = await ProjectIdAsync("Default");
        await SeedDatabase.ExecuteAsync(api, $"""
            UPDATE dbo.Tickets SET ProjectId = {nullSoft} WHERE TicketId = 5;
            INSERT INTO dbo.UserSettings (UserId, SelectedProjectId) VALUES (N'{DemoData.AdminUser}', {nullSoft});
            """);
        using var comment = await client.PostAsJsonAsync("/api/ticket/5/activity/AddComment", new TicketActivityValues("<p>A narwhal was seen.</p>", null, null, false));
        comment.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await NarwhalsAsync(client)).ShouldBe([5]);

        await DeleteAsync(client, nullSoft, defaultId);
        await SeedDatabase.ExecuteAsync(api, $"UPDATE dbo.UserSettings SET SelectedProjectId = {defaultId} WHERE UserId = N'{DemoData.AdminUser}';");

        (await NarwhalsAsync(client)).ShouldBe([5]);
    }

    /// <summary>The original refuses with one project only, or a project to move to that does not exist, and goes back to the edit page.</summary>
    [Fact]
    [Trait("Item", "P-018")]
    public async Task A_delete_is_refused_with_one_project_or_no_project_to_move_to()
    {
        using var client = await SignedInClientAsync(Admin);
        var nullSoft = await ProjectIdAsync("NullSoft");
        var defaultId = await ProjectIdAsync("Default");

        (await DeleteAsync(client, nullSoft, 9999)).ShouldBe(new ProjectDeletedDto(false));
        await SeedDatabase.ExecuteAsync(api, $"DELETE FROM dbo.Projects WHERE ProjectId = {nullSoft};");
        (await DeleteAsync(client, defaultId, defaultId)).ShouldBe(new ProjectDeletedDto(false));

        (await SeedDatabase.LinesAsync(api, "SELECT ProjectName + N'|' + CONVERT(nvarchar(10), (SELECT COUNT(*) FROM dbo.Tickets t WHERE t.ProjectId = p.ProjectId)) FROM dbo.Projects p;"))
            .ShouldBe(["Default|37"]);
    }

    [Fact]
    [Trait("Item", "P-018")]
    public async Task A_delete_of_a_project_that_does_not_exist_goes_back_to_the_list()
    {
        using var client = await SignedInClientAsync(Admin);

        (await DeleteAsync(client, 9999, await ProjectIdAsync("Default"))).ShouldBe(new ProjectDeletedDto(true));

        (await SeedDatabase.LinesAsync(api, "SELECT CONVERT(nvarchar(10), COUNT(*)) FROM dbo.Projects;")).ShouldBe(["2"]);
    }

    [Fact]
    [Trait("Item", "P-018")]
    public async Task A_delete_without_a_project_to_move_to_is_refused_with_the_dialogs_message()
    {
        using var client = await SignedInClientAsync(Admin);

        using var response = await client.PostAsJsonAsync($"/api/admin/projects/{await ProjectIdAsync("NullSoft")}/delete", new ReassignProject());

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).ShouldContain("Please select a project.");
    }

    /// <summary>The help desk and the internal users are refused every action: administrators only (the original's <c>TdAuthorize</c>).</summary>
    [Theory]
    [Trait("Item", "P-018")]
    [InlineData("staff@example.com", "GET", "/api/admin/projects")]
    [InlineData("staff@example.com", "POST", "/api/admin/projects")]
    [InlineData("staff@example.com", "GET", "/api/admin/projects/1")]
    [InlineData("staff@example.com", "POST", "/api/admin/projects/1")]
    [InlineData("staff@example.com", "POST", "/api/admin/projects/1/delete")]
    [InlineData("user@example.com", "GET", "/api/admin/projects")]
    [InlineData("user@example.com", "POST", "/api/admin/projects")]
    [InlineData("user@example.com", "GET", "/api/admin/projects/1")]
    [InlineData("user@example.com", "POST", "/api/admin/projects/1")]
    [InlineData("user@example.com", "POST", "/api/admin/projects/1/delete")]
    public async Task A_user_who_is_no_administrator_is_refused(string userName, string method, string address)
    {
        using var client = await SignedInClientAsync(userName);
        using var request = new HttpRequestMessage(new HttpMethod(method), address);
        request.Content = method == "POST" ? JsonContent.Create(new { projectName = "Alpha", reassignTo = 2 }) : null;

        using var response = await client.SendAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await SeedDatabase.LinesAsync(api, "SELECT ProjectName FROM dbo.Projects ORDER BY ProjectId;")).ShouldBe(["Default", "NullSoft"]);
    }

    private static async Task<ProjectSavedDto?> UpdateAsync(HttpClient client, int projectId, string name, string description)
    {
        using var response = await client.PostAsJsonAsync($"/api/admin/projects/{projectId}", new ProjectForm { ProjectName = name, ProjectDescription = description });
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return await response.Content.ReadFromJsonAsync<ProjectSavedDto>();
    }

    private static async Task<ProjectDeletedDto?> DeleteAsync(HttpClient client, int projectId, int reassignTo)
    {
        using var response = await client.PostAsJsonAsync($"/api/admin/projects/{projectId}/delete", new ReassignProject { ReassignTo = reassignTo });
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return await response.Content.ReadFromJsonAsync<ProjectDeletedDto>();
    }

    /// <summary>The tickets a search for the test's word finds, searched until one is found: the index takes a save in the background. Gives up after 30 seconds.</summary>
    private static async Task<int[]> NarwhalsAsync(HttpClient client)
    {
        int[] found = [];
        await Eventually.UntilAsync(
            async () => (found = [.. (await client.GetFromJsonAsync<SearchResultsDto>("/api/search?term=narwhal"))!.Tickets.Select(ticket => ticket.TicketId)]).Length > 0,
            TimeSpan.FromSeconds(30));
        return found;
    }

    private async Task<int> ProjectIdAsync(string name) =>
        int.Parse((await SeedDatabase.LinesAsync(api, $"SELECT CONVERT(nvarchar(10), ProjectId) FROM dbo.Projects WHERE ProjectName = N'{name}';")).Single(), CultureInfo.InvariantCulture);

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
