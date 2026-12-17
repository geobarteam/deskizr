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
/// Roadmap item P-016 on the API, through its real entry point and container on a real database the demo data was seeded into: the
/// search (<c>TicketDesk.Web.Client/Controllers/SearchController.cs</c>, <c>TicketDesk.Search.Lucene/</c>), its index updated after a save
/// by the API's background queue (DEV-13) and rebuilt from the database at start (DEV-12). The in-process twin of <c>SearchParityTests</c>,
/// for the mutation check. Each test puts the tickets back as it found them.
/// </summary>
public sealed class TicketDeskSearchApiTests(ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskSearchApiTests> api)
    : IClassFixture<ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskSearchApiTests>>, IAsyncLifetime
{
    private const string Staff = "staff@example.com";

    private const string Admin = "admin@example.com";

    /// <summary>The search index's folder this test class gives its host (roadmap Q-5's setting).</summary>
    private readonly string _indexFolder = Path.Combine(Path.GetTempPath(), "Deskizr_Test_SearchIndex", "p016-" + Guid.NewGuid().ToString("N"));

    private WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program>? _host;

    private WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program> Host => _host!;

    public async Task InitializeAsync()
    {
        _host = api.WithWebHostBuilder(builder => builder.UseSetting("TicketDesk:DemoModeEnabled", "true").UseSetting("TicketDesk:SearchIndexPath", _indexFolder));
        _ = _host.Server; // The start seeds the demo data: the tickets and the demo users.
        api.Clock.Advance(TimeSpan.FromDays(1)); // The activities come after the seeded events.
        await SeedDatabase.ExecuteAsync(api, """
            IF OBJECT_ID(N'dbo.p016_Tickets', N'U') IS NOT NULL DROP TABLE dbo.p016_Tickets;
            SELECT TicketId, Title, Details, TicketStatus, AssignedTo, Owner, Priority, LastUpdateBy, LastUpdateDate, CurrentStatusSetBy, CurrentStatusDate
            INTO dbo.p016_Tickets FROM dbo.Tickets;
            DELETE FROM dbo.TicketSubscribers;
            DELETE FROM dbo.UserSettings;
            """);
    }

    public async Task DisposeAsync()
    {
        await SeedDatabase.ExecuteAsync(api, """
            DELETE FROM dbo.TicketEventNotifications;
            DELETE FROM dbo.TicketEvents WHERE ForActivity NOT IN (32768, 65536) OR TicketId NOT IN (SELECT TicketId FROM dbo.p016_Tickets);
            DELETE FROM dbo.TicketTags WHERE TicketId NOT IN (SELECT TicketId FROM dbo.p016_Tickets);
            DELETE FROM dbo.TicketSubscribers;
            DELETE FROM dbo.Tickets WHERE TicketId NOT IN (SELECT TicketId FROM dbo.p016_Tickets);
            DELETE FROM dbo.UserSettings;
            UPDATE t SET t.Title = s.Title, t.Details = s.Details, t.TicketStatus = s.TicketStatus, t.AssignedTo = s.AssignedTo, t.Owner = s.Owner, t.Priority = s.Priority,
                t.LastUpdateBy = s.LastUpdateBy, t.LastUpdateDate = s.LastUpdateDate, t.CurrentStatusSetBy = s.CurrentStatusSetBy,
                t.CurrentStatusDate = s.CurrentStatusDate
            FROM dbo.Tickets t JOIN dbo.p016_Tickets s ON s.TicketId = t.TicketId;
            DROP TABLE dbo.p016_Tickets;
            """);
        if (_host is not null)
        {
            await _host.DisposeAsync();
        }
    }

    /// <summary>
    /// A comment saved is indexed after the save and found by a word of it, with the ticket as the search page shows it; with a project
    /// selected only that project is searched, and the project line names it.
    /// </summary>
    [Fact]
    [Trait("Item", "P-016")]
    public async Task A_comment_saved_is_found_and_a_selected_project_restricts_the_results()
    {
        using var client = await SignedInClientAsync(Staff);
        using var comment = await client.PostAsJsonAsync("/api/ticket/30/activity/AddComment", new TicketActivityValues("<p>Checked the periscope today.</p>", null, null, false));
        comment.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var found = await FoundAsync(client, "periscope", 1);

        found.ProjectLine.ShouldBe("Showing results from all projects");
        var ticket = found.Tickets.ShouldHaveSingleItem();
        (ticket.TicketId, ticket.Title, ticket.TicketStatusName, ticket.ProjectName, ticket.Priority, ticket.Category, ticket.TicketType)
            .ShouldBe((30, "Test Ticket K1", "Active", "Default", "Low", "Software", "Problem"));
        ticket.Tags.ShouldBe(["test", "moretest"]);
        (ticket.AssignedToName, ticket.OwnerName, ticket.LastUpdateByName).ShouldBe(("Admin User", "Regular User", "HelpDesk User"));
        ticket.DetailsText.ShouldBe("Lorem ipsum dolor sit amet, consectetur adipiscing elit fusce vel sapien elit in malesuada semper mi\n\n...");

        await ChangeProjectAsync(client, await ProjectIdAsync("NullSoft"));
        var inNullSoft = await SearchAsync(client, "periscope");
        inNullSoft.ProjectLine.ShouldBe("Showing results from project: NullSoft");
        inNullSoft.Tickets.ShouldBeEmpty();

        await ChangeProjectAsync(client, await ProjectIdAsync("Default"));
        var inDefault = await SearchAsync(client, "periscope");
        inDefault.ProjectLine.ShouldBe("Showing results from project: Default");
        inDefault.Tickets.Select(found => found.TicketId).ShouldBe([30]);
    }

    /// <summary>Without a term nothing is searched: no project line, no ticket.</summary>
    [Theory]
    [Trait("Item", "P-016")]
    [InlineData("/api/search")]
    [InlineData("/api/search?term=")]
    public async Task Without_a_term_nothing_is_searched(string address)
    {
        using var client = await SignedInClientAsync(Staff);

        var results = await AnswerAsync(client, address);

        results.ProjectLine.ShouldBeNull();
        results.Tickets.ShouldBeEmpty();
    }

    /// <summary>
    /// DEV-12: the index is rebuilt from the database at start, so the demo tickets are found without a save, and a search answers at most
    /// 20 tickets, as the original's collector of 20.
    /// </summary>
    [Fact]
    [Trait("Item", "P-016")]
    public async Task DEV12_the_index_is_rebuilt_from_the_database_at_start_and_a_search_answers_at_most_20()
    {
        using var client = await SignedInClientAsync(Staff);

        (await FoundAsync(client, "K1", 1)).Tickets.Select(found => found.Title).ShouldBe(["Test Ticket K1"]);
        (await FoundAsync(client, "moretest", 20)).Tickets.Length.ShouldBe(20);
    }

    /// <summary>A ticket edited is indexed after the save, by its new title (written after the code, for the mutation check).</summary>
    [Fact]
    [Trait("Item", "P-016")]
    public async Task A_ticket_edited_is_found_by_its_new_title()
    {
        using var client = await SignedInClientAsync(Admin);
        using var edit = await client.PostAsJsonAsync("/api/ticket/31/activity/EditTicketInfo", new TicketActivityValues(null, null, null, false, new TicketEditValues(
            1, "Test Ticket L1 hovercraft", "Question", "Hardware", "Low", "test,moretest", null, null, null, null, null, "Some details", DemoData.AdminUser)));
        edit.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await FoundAsync(client, "hovercraft", 1)).Tickets.Select(found => found.TicketId).ShouldBe([31]);
    }

    /// <summary>
    /// The tickets found come best match first: a new ticket with the word in its title before a ticket with it in a comment, as the
    /// title weighs more (written after the code, for the mutation check).
    /// </summary>
    [Fact]
    [Trait("Item", "P-016")]
    public async Task A_new_ticket_is_found_and_a_title_match_comes_before_a_comment_match()
    {
        using var client = await SignedInClientAsync(Staff);
        using var comment = await client.PostAsJsonAsync("/api/ticket/32/activity/AddComment", new TicketActivityValues("<p>Like a zeppelin.</p>", null, null, false));
        comment.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        using var created = await client.PostAsJsonAsync("/api/ticket/new", new NewTicket
        {
            ProjectId = 1,
            Title = "P016 Zeppelin repair",
            TicketType = "Problem",
            Category = "Hardware",
            Details = "<p>It leaks</p>",
            IsHtml = true,
        });
        created.StatusCode.ShouldBe(HttpStatusCode.OK);
        var id = (await created.Content.ReadFromJsonAsync<CreatedTicketDto>())!.TicketId;

        (await FoundAsync(client, "zeppelin", 2)).Tickets.Select(found => found.TicketId).ShouldBe([id, 32]);
    }

    /// <summary>
    /// A save indexes only the tickets it saved: a ticket changed in the database behind the API's back is not indexed again when another
    /// ticket is saved (written after the code, for the mutation check). The rebuild at start is waited for first, and the saved ticket's
    /// word is found before the other ticket is searched, so the update the save queued has been committed: no timing decides the outcome.
    /// </summary>
    [Fact]
    [Trait("Item", "P-016")]
    public async Task A_save_indexes_only_the_tickets_it_saved()
    {
        using var client = await SignedInClientAsync(Staff);
        (await FoundAsync(client, "K1", 1)).Tickets.Length.ShouldBe(1); // The rebuild at start is committed.
        await SeedDatabase.ExecuteAsync(api, "UPDATE dbo.Tickets SET Title = N'Test Ticket L1 submarine' WHERE TicketId = 31;");
        using var comment = await client.PostAsJsonAsync("/api/ticket/30/activity/AddComment", new TicketActivityValues("<p>Checked the bathysphere.</p>", null, null, false));
        comment.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await FoundAsync(client, "bathysphere", 1)).Tickets.Select(found => found.TicketId).ShouldBe([30]);

        (await SearchAsync(client, "submarine")).Tickets.ShouldBeEmpty();
    }

    /// <summary>The index stands in the folder the setting names (roadmap Q-5; written after the code, for the mutation check).</summary>
    [Fact]
    [Trait("Item", "P-016")]
    public async Task The_index_stands_in_the_folder_the_setting_names()
    {
        using var client = await SignedInClientAsync(Staff);

        await SearchAsync(client, "K1"); // The index is opened by its first use.

        Directory.GetFiles(_indexFolder).Select(Path.GetFileName).ShouldContain("segments.gen");
    }

    /// <summary>
    /// With one project the results have no project line, as the original shows it only when more than one project exists (written after the
    /// code, for the mutation check).
    /// </summary>
    [Fact]
    [Trait("Item", "P-016")]
    public async Task With_one_project_the_results_have_no_project_line()
    {
        var nullSoft = await ProjectIdAsync("NullSoft");
        await SeedDatabase.ExecuteAsync(api, "DELETE FROM dbo.Projects WHERE ProjectName = N'NullSoft';");
        try
        {
            using var client = await SignedInClientAsync(Staff);

            var found = await FoundAsync(client, "K1", 1);

            found.ProjectLine.ShouldBeNull();
            found.Tickets.Select(ticket => ticket.Title).ShouldBe(["Test Ticket K1"]);
        }
        finally
        {
            await SeedDatabase.ExecuteAsync(api,
                $"SET IDENTITY_INSERT dbo.Projects ON; INSERT INTO dbo.Projects (ProjectId, ProjectName, ProjectDescription) VALUES ({nullSoft}, N'NullSoft', N'NullSoft Rocks'); SET IDENTITY_INSERT dbo.Projects OFF;");
        }
    }

    /// <summary>A pending user is no ticket user: the search is refused (the original's <c>TdAuthorize</c> roles).</summary>
    [Fact]
    [Trait("Item", "P-016")]
    public async Task A_user_without_a_ticket_users_role_is_refused()
    {
        await SeedDatabase.ExecuteAsync(api, $"""
            IF NOT EXISTS (SELECT 1 FROM dbo.IdentityUsers WHERE UserName = N'p016-pending@example.com')
            BEGIN
                DECLARE @pending nvarchar(128) = CONVERT(nvarchar(128), NEWID());
                INSERT INTO dbo.IdentityUsers (Id, DisplayName, Email, EmailConfirmed, PasswordHash, SecurityStamp, PhoneNumber, PhoneNumberConfirmed,
                    TwoFactorEnabled, LockoutEndDateUtc, LockoutEnabled, AccessFailedCount, UserName)
                SELECT @pending, N'Pending User', N'p016-pending@example.com', 0, PasswordHash, SecurityStamp, NULL, 0, 0, NULL, 1, 0, N'p016-pending@example.com'
                FROM dbo.IdentityUsers WHERE UserName = N'user@example.com';
                INSERT INTO dbo.IdentityUserRoles (UserId, RoleId) SELECT @pending, Id FROM dbo.IdentityRoles WHERE Name = N'{TicketDeskRoles.PendingUsers}';
            END
            """);
        using var client = await SignedInClientAsync("p016-pending@example.com");

        using var response = await client.GetAsync("/api/search?term=test");

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    /// <summary>Searches until <paramref name="count"/> tickets are found: the index takes a save in the background. Gives up after 30 seconds.</summary>
    private static async Task<SearchResultsDto> FoundAsync(HttpClient client, string term, int count)
    {
        var until = DateTime.UtcNow.AddSeconds(30);
        var results = await SearchAsync(client, term);
        while (results.Tickets.Length < count && DateTime.UtcNow < until)
        {
            await Task.Delay(200);
            results = await SearchAsync(client, term);
        }

        return results;
    }

    private static Task<SearchResultsDto> SearchAsync(HttpClient client, string term) =>
        AnswerAsync(client, $"/api/search?term={Uri.EscapeDataString(term)}");

    private static async Task<SearchResultsDto> AnswerAsync(HttpClient client, string address)
    {
        using var response = await client.GetAsync(address);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<SearchResultsDto>())!;
    }

    private static async Task ChangeProjectAsync(HttpClient client, int projectId)
    {
        using var response = await client.PostAsJsonAsync("/api/navigation/change-project", new ChangeProject(projectId));
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    private async Task<int> ProjectIdAsync(string name) =>
        int.Parse((await SeedDatabase.LinesAsync(api, $"SELECT CONVERT(nvarchar(10), ProjectId) FROM dbo.Projects WHERE ProjectName = N'{name}';")).Single(), System.Globalization.CultureInfo.InvariantCulture);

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
