using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Deskizr.Contracts.Tickets;
using Deskizr.Contracts.Users;
using Microsoft.AspNetCore.Mvc.Testing;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// Roadmap item P-010 on the API, through its real entry point and container on a real database the demo data was seeded into: a ticket's
/// page and its watch button (<c>TicketDesk.Web.Client/Controllers/TicketController.cs:47-59, 118-169</c>), for the ticket users only
/// (BR-12: every role against both actions). The in-process twin of <c>TicketViewParityTests</c>, for the mutation check.
/// </summary>
public sealed class TicketDeskTicketApiTests(ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskTicketApiTests> api)
    : IClassFixture<ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskTicketApiTests>>, IAsyncLifetime
{
    private const string Staff = "staff@example.com";
    private const string Regular = "user@example.com";
    private const string Admin = "admin@example.com";

    private readonly string _fileStore = Path.Combine(Path.GetTempPath(), $"deskizr-p010-{Guid.NewGuid():N}");

    private WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program>? _host;

    private WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program> Host => _host!;

    public async Task InitializeAsync()
    {
        _host = api.WithWebHostBuilder(builder => builder
            .UseSetting("TicketDesk:DemoModeEnabled", "true")
            .UseSetting("TicketDesk:FileStorePath", _fileStore));
        _ = _host.Server; // The start seeds the demo data: the tickets and the demo users.
        await SeedDatabase.ExecuteAsync(api, "DELETE FROM dbo.TicketEventNotifications; DELETE FROM dbo.TicketSubscribers;");
    }

    public async Task DisposeAsync()
    {
        if (_host is not null)
        {
            await _host.DisposeAsync();
        }

        if (Directory.Exists(_fileStore))
        {
            Directory.Delete(_fileStore, recursive: true);
        }
    }

    [Fact]
    [Trait("Item", "P-010")]
    public async Task The_ticket_answers_its_details_names_activities_and_history()
    {
        using var client = await SignedInClientAsync(Staff);
        var id = await TicketIdAsync("Test Ticket A");

        var ticket = await GetTicketAsync(client, id);

        ticket.TicketId.ShouldBe(id);
        ticket.Title.ShouldBe("Test Ticket A");
        (ticket.TicketStatus, ticket.TicketStatusName).ShouldBe(("Active", "Active"));
        ticket.ProjectName.ShouldBe("Default");
        ticket.Tags.ShouldBe(["test", "moretest"]);
        (ticket.Priority, ticket.Category, ticket.TicketType).ShouldBe(("Low", "Software", "Problem"));
        (ticket.AssignedToName, ticket.OwnerName, ticket.CreatedByName).ShouldBe(("Admin User", "Regular User", "Regular User"));
        (ticket.LastUpdateByName, ticket.CurrentStatusSetByName).ShouldBe(("HelpDesk User", "HelpDesk User"));
        (ticket.DueDate, ticket.TargetDate, ticket.ResolutionDate, ticket.EstimatedDuration, ticket.ActualDuration).ShouldBe((null, null, null, null, null));
        ticket.DetailsHtml.ShouldStartWith("<p>Lorem ipsum dolor sit amet, ");
        ticket.Subscribers.ShouldBeEmpty();
        ticket.IsSubscribed.ShouldBeFalse();
        ticket.Activities.ShouldBe([new("AddComment", "Comment"), new("TakeOver", "Take Over"), new("ReAssign", "Re-assign"), new("ModifyAttachments", "Edit Attachments")]);
        ticket.Events.Select(e => (e.EventByName, e.EventDescription, e.CommentHtml)).ShouldBe([("Regular User", "created the ticket", (string?)null)]);
        ticket.Files.ShouldBeEmpty();
    }

    /// <summary>An administrator may also act as the ticket's owner (<c>TdDomainSecurityProviderBase.cs:107-111</c>).</summary>
    [Fact]
    [Trait("Item", "P-010")]
    public async Task An_administrator_gets_the_activities_of_the_owner_too()
    {
        await SeedDatabase.ExecuteAsync(api, "UPDATE dbo.Tickets SET AssignedTo = NULL WHERE Title = N'Test Ticket A';");
        try
        {
            using var client = await SignedInClientAsync(Admin);

            var ticket = await GetTicketAsync(client, await TicketIdAsync("Test Ticket A"));

            ticket.Activities.Select(activity => activity.Name).ShouldBe(["AddComment", "TakeOver", "Assign", "ForceClose", "ModifyAttachments", "EditTicketInfo"]);
        }
        finally
        {
            await SeedDatabase.ExecuteAsync(api, $"UPDATE dbo.Tickets SET AssignedTo = N'{Deskizr.Application.Tickets.Domain.DemoData.AdminUser}' WHERE Title = N'Test Ticket A';");
        }
    }

    [Fact]
    [Trait("Item", "P-010")]
    public async Task Markdown_is_rendered_and_html_is_sanitized()
    {
        var id = await TicketIdAsync("Test Ticket C");
        await SeedDatabase.ExecuteAsync(api, $"""
            UPDATE dbo.Tickets SET Details = N'Some **bold** text' + NCHAR(10) + N'next line <script>x()</script> see http://example.com/page' WHERE TicketId = {id};
            INSERT INTO dbo.TicketEvents (TicketId, EventDescription, Comment, IsHtml, EventBy, EventDate, ForActivity)
            VALUES ({id}, N'commented', N'<p>Hi <b>there</b></p><script>y()</script><img src="x.png" onerror="z()">', 1, N'{Deskizr.Application.Tickets.Domain.DemoData.StaffUser}', DATEADD(minute, 5, SYSDATETIMEOFFSET()), 1),
                   ({id}, N'commented', N'*plain* markdown', 0, N'{Deskizr.Application.Tickets.Domain.DemoData.StaffUser}', DATEADD(minute, 4, SYSDATETIMEOFFSET()), 1);
            """);
        using var client = await SignedInClientAsync(Staff);

        var ticket = await GetTicketAsync(client, id);

        ticket.DetailsHtml.ShouldContain("<strong>bold</strong>");
        ticket.DetailsHtml.ShouldContain("text<br>");
        ticket.DetailsHtml.ShouldContain("<a href=\"http://example.com/page\">http://example.com/page</a>");
        ticket.DetailsHtml.ShouldNotContain("script");
        ticket.Events.Select(e => e.CommentHtml).ShouldBe([
            """<p>Hi <b>there</b></p><img src="x.png">""",
            "<p><em>plain</em> markdown</p>\n",
            null,
        ]);
    }

    [Fact]
    [Trait("Item", "P-010")]
    public async Task Watch_subscribes_the_user_and_again_ends_it()
    {
        using var client = await SignedInClientAsync(Staff);
        var id = await TicketIdAsync("Test Ticket A");

        (await ChangeSubscriptionAsync(client, id)).IsSubscribed.ShouldBeTrue();

        var watched = await GetTicketAsync(client, id);
        watched.IsSubscribed.ShouldBeTrue();
        watched.Subscribers.ShouldBe(["HelpDesk User"]);

        (await ChangeSubscriptionAsync(client, id)).IsSubscribed.ShouldBeFalse();

        var unwatched = await GetTicketAsync(client, id);
        unwatched.IsSubscribed.ShouldBeFalse();
        unwatched.Subscribers.ShouldBeEmpty();
    }

    /// <summary>
    /// P-014: unwatching a ticket the user got a notification from ends the subscription and removes the user's notifications with it, as
    /// the original's save does (<c>TicketController.ChangeTicketSubscription</c>); another subscriber's notification stays.
    /// </summary>
    [Fact]
    [Trait("Item", "P-014")]
    public async Task Unwatch_removes_the_users_notifications_with_the_subscription()
    {
        var id = await TicketIdAsync("Test Ticket F");
        await SeedDatabase.ExecuteAsync(api, $"""
            DELETE FROM dbo.TicketEventNotifications WHERE TicketId = {id};
            INSERT INTO dbo.TicketSubscribers (TicketId, SubscriberId) SELECT {id}, Id FROM dbo.IdentityUsers WHERE UserName IN (N'{Staff}', N'{Regular}');
            INSERT INTO dbo.TicketEventNotifications (TicketId, EventId, SubscriberId, IsNew, IsRead)
            SELECT e.TicketId, e.EventId, s.SubscriberId, 1, 0 FROM dbo.TicketEvents e JOIN dbo.TicketSubscribers s ON s.TicketId = e.TicketId WHERE e.TicketId = {id};
            """);
        using var client = await SignedInClientAsync(Staff);

        (await ChangeSubscriptionAsync(client, id)).IsSubscribed.ShouldBeFalse();

        (await SeedDatabase.LinesAsync(api, $"SELECT u.UserName FROM dbo.TicketEventNotifications n JOIN dbo.IdentityUsers u ON u.Id = n.SubscriberId WHERE n.TicketId = {id};"))
            .ShouldBe([Regular]);
    }

    /// <summary>A subscriber who is no user is listed without a name (written after the code, for the mutation check).</summary>
    [Fact]
    [Trait("Item", "P-010")]
    public async Task A_subscriber_who_is_no_user_is_listed_without_a_name()
    {
        var id = await TicketIdAsync("Test Ticket E");
        await SeedDatabase.ExecuteAsync(api, $"INSERT INTO dbo.TicketSubscribers (TicketId, SubscriberId) VALUES ({id}, N'no-such-user');");
        using var client = await SignedInClientAsync(Staff);

        (await GetTicketAsync(client, id)).Subscribers.ShouldBe([string.Empty]);
    }

    [Fact]
    [Trait("Item", "P-010")]
    public async Task The_files_of_the_ticket_are_listed_by_name()
    {
        var id = await TicketIdAsync("Test Ticket D");
        var folder = Path.Combine(_fileStore, "ticketdesk-attachments", id.ToString(System.Globalization.CultureInfo.InvariantCulture));
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, "notes.txt"), "Some notes.");
        await File.WriteAllTextAsync(Path.Combine(folder, "b-list.csv"), "a,b");
        using var client = await SignedInClientAsync(Staff);

        (await GetTicketAsync(client, id)).Files.ShouldBe(["b-list.csv", "notes.txt"]);
    }

    [Fact]
    [Trait("Item", "P-010")]
    public async Task A_ticket_that_does_not_exist_is_not_found()
    {
        using var client = await SignedInClientAsync(Staff);

        using var get = await client.GetAsync("/api/ticket/999999");
        using var post = await client.PostAsJsonAsync("/api/ticket/999999/change-subscription", new { });

        get.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        post.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await get.Content.ReadAsStringAsync()).ShouldContain("\"title\":\"No ticket 999999.\"");
        (await post.Content.ReadAsStringAsync()).ShouldContain("\"title\":\"No ticket 999999.\"");
    }

    /// <summary>Every role against both actions (BR-12): the ticket users read and watch any ticket; a pending user is refused.</summary>
    [Theory]
    [Trait("Item", "P-010")]
    [InlineData(TicketDeskRoles.Administrators, HttpStatusCode.OK)]
    [InlineData(TicketDeskRoles.HelpDeskUsers, HttpStatusCode.OK)]
    [InlineData(TicketDeskRoles.InternalUsers, HttpStatusCode.OK)]
    [InlineData(TicketDeskRoles.PendingUsers, HttpStatusCode.Forbidden)]
    public async Task Each_role_reads_and_watches_a_ticket_as_its_role_allows(string role, HttpStatusCode expected)
    {
        var userName = $"p010-api-{role.ToLowerInvariant()}@example.com";
        await SeedDatabase.ExecuteAsync(api, $"""
            IF NOT EXISTS (SELECT 1 FROM dbo.IdentityUsers WHERE UserName = N'{userName}')
            BEGIN
                DECLARE @id nvarchar(128) = CONVERT(nvarchar(128), NEWID());
                INSERT INTO dbo.IdentityUsers (Id, DisplayName, Email, EmailConfirmed, PasswordHash, SecurityStamp, PhoneNumber, PhoneNumberConfirmed,
                    TwoFactorEnabled, LockoutEndDateUtc, LockoutEnabled, AccessFailedCount, UserName)
                SELECT @id, N'Role User', N'{userName}', 0, PasswordHash, SecurityStamp, NULL, 0, 0, NULL, 1, 0, N'{userName}'
                FROM dbo.IdentityUsers WHERE UserName = N'{Regular}';
                INSERT INTO dbo.IdentityUserRoles (UserId, RoleId) SELECT @id, Id FROM dbo.IdentityRoles WHERE Name = N'{role}';
            END
            """);
        using var client = await SignedInClientAsync(userName);
        var id = await TicketIdAsync("Test Ticket B");

        using var get = await client.GetAsync($"/api/ticket/{id}");
        using var post = await client.PostAsJsonAsync($"/api/ticket/{id}/change-subscription", new { });

        get.StatusCode.ShouldBe(expected);
        post.StatusCode.ShouldBe(expected);
    }

    private static async Task<TicketDto> GetTicketAsync(HttpClient client, int id)
    {
        using var response = await client.GetAsync($"/api/ticket/{id}");
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<TicketDto>())!;
    }

    private static async Task<TicketSubscriptionDto> ChangeSubscriptionAsync(HttpClient client, int id)
    {
        using var response = await client.PostAsJsonAsync($"/api/ticket/{id}/change-subscription", new { });
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<TicketSubscriptionDto>())!;
    }

    private async Task<int> TicketIdAsync(string title) =>
        int.Parse(
            (await SeedDatabase.LinesAsync(api, $"SELECT CONVERT(nvarchar(10), TicketId) FROM dbo.Tickets WHERE Title = N'{title}';")).Single(),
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
