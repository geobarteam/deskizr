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
/// Roadmap item P-012 on the API, through its real entry point and container on a real database the demo data was seeded into: an
/// activity's form and its post (<c>TicketDesk.Web.Client/Controllers/TicketActivityController.cs</c>), each activity allowed only by the
/// ticket's state and the user's role (BR-12: every role against every activity, with the refused cases). The in-process twin of
/// <c>TicketWorkflowParityTests</c>, for the mutation check. Each test puts the tickets back as it found them.
/// </summary>
public sealed class TicketDeskTicketActivityApiTests(ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskTicketActivityApiTests> api)
    : IClassFixture<ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskTicketActivityApiTests>>, IAsyncLifetime
{
    private const string Staff = "staff@example.com";
    private const string Admin = "admin@example.com";
    private const string Internal = "p012-internal@example.com";
    private const string Regular = "user@example.com";
    private const string Pending = "p012-pending@example.com";

    private WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program>? host;

    private WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program> Host => host!;

    public async Task InitializeAsync()
    {
        host = api.WithWebHostBuilder(builder => builder.UseSetting("TicketDesk:DemoModeEnabled", "true"));
        _ = host.Server; // The start seeds the demo data: the tickets and the demo users.
        api.Clock.Advance(TimeSpan.FromDays(1)); // The activities come after the seeded events.
        await SeedDatabase.ExecuteAsync(api, $"""
            IF OBJECT_ID(N'dbo.p012_Tickets', N'U') IS NOT NULL DROP TABLE dbo.p012_Tickets;
            SELECT TicketId, TicketStatus, AssignedTo, Owner, Priority, LastUpdateBy, LastUpdateDate, CurrentStatusSetBy, CurrentStatusDate
            INTO dbo.p012_Tickets FROM dbo.Tickets;
            DELETE FROM dbo.TicketSubscribers;
            IF NOT EXISTS (SELECT 1 FROM dbo.IdentityUsers WHERE UserName = N'{Internal}')
            BEGIN
                DECLARE @id nvarchar(128) = CONVERT(nvarchar(128), NEWID());
                INSERT INTO dbo.IdentityUsers (Id, DisplayName, Email, EmailConfirmed, PasswordHash, SecurityStamp, PhoneNumber, PhoneNumberConfirmed,
                    TwoFactorEnabled, LockoutEndDateUtc, LockoutEnabled, AccessFailedCount, UserName)
                SELECT @id, N'Internal User', N'{Internal}', 0, PasswordHash, SecurityStamp, NULL, 0, 0, NULL, 1, 0, N'{Internal}'
                FROM dbo.IdentityUsers WHERE UserName = N'{Regular}';
                INSERT INTO dbo.IdentityUserRoles (UserId, RoleId) SELECT @id, Id FROM dbo.IdentityRoles WHERE Name = N'{TicketDeskRoles.InternalUsers}';
            END
            IF NOT EXISTS (SELECT 1 FROM dbo.IdentityUsers WHERE UserName = N'{Pending}')
            BEGIN
                DECLARE @pending nvarchar(128) = CONVERT(nvarchar(128), NEWID());
                INSERT INTO dbo.IdentityUsers (Id, DisplayName, Email, EmailConfirmed, PasswordHash, SecurityStamp, PhoneNumber, PhoneNumberConfirmed,
                    TwoFactorEnabled, LockoutEndDateUtc, LockoutEnabled, AccessFailedCount, UserName)
                SELECT @pending, N'Pending User', N'{Pending}', 0, PasswordHash, SecurityStamp, NULL, 0, 0, NULL, 1, 0, N'{Pending}'
                FROM dbo.IdentityUsers WHERE UserName = N'{Regular}';
                INSERT INTO dbo.IdentityUserRoles (UserId, RoleId) SELECT @pending, Id FROM dbo.IdentityRoles WHERE Name = N'{TicketDeskRoles.PendingUsers}';
            END
            """);
    }

    public async Task DisposeAsync()
    {
        await SeedDatabase.ExecuteAsync(api, """
            DELETE FROM dbo.TicketEvents WHERE ForActivity NOT IN (32768, 65536);
            DELETE FROM dbo.TicketSubscribers;
            UPDATE t SET t.TicketStatus = s.TicketStatus, t.AssignedTo = s.AssignedTo, t.Owner = s.Owner, t.Priority = s.Priority,
                t.LastUpdateBy = s.LastUpdateBy, t.LastUpdateDate = s.LastUpdateDate, t.CurrentStatusSetBy = s.CurrentStatusSetBy,
                t.CurrentStatusDate = s.CurrentStatusDate
            FROM dbo.Tickets t JOIN dbo.p012_Tickets s ON s.TicketId = t.TicketId;
            DROP TABLE dbo.p012_Tickets;
            """);
        if (host is not null)
        {
            await host.DisposeAsync();
        }
    }

    [Fact]
    [Trait("Item", "P-012")]
    public async Task A_comment_is_written_as_an_event_by_the_user()
    {
        using var client = await SignedInClientAsync(Staff);
        var id = await TicketIdAsync("Test Ticket A");

        using var response = await client.PostAsJsonAsync($"/api/ticket/{id}/activity/AddComment", new TicketActivityValues("Looked at it.", null, null, false));

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var ticket = await GetTicketAsync(client, id);
        ticket.Events.Select(e => (e.EventByName, e.EventDescription, e.CommentHtml)).ShouldBe(
            [("HelpDesk User", "added comment", "<p>Looked at it.</p>\n"), ("Regular User", "created the ticket", (string?)null)]);
        (ticket.TicketStatusName, ticket.LastUpdateByName, ticket.AssignedToName).ShouldBe(("Active", "HelpDesk User", "Admin User"));
    }

    /// <summary>The event names the user assigned and the priority changed; the owner and both assignees are subscribed; the status records who set it.</summary>
    [Fact]
    [Trait("Item", "P-012")]
    public async Task Pass_names_the_user_and_the_priority_and_subscribes_both_assignees()
    {
        using var client = await SignedInClientAsync(Admin);
        using var staff = await SignedInClientAsync(Staff);
        var id = await TicketIdAsync("Test Ticket A");

        using var pass = await client.PostAsJsonAsync($"/api/ticket/{id}/activity/Pass", new TicketActivityValues(null, DemoData.StaffUser, "High", false));
        api.Clock.Advance(TimeSpan.FromMinutes(1));
        using var resolve = await staff.PostAsJsonAsync($"/api/ticket/{id}/activity/Resolve", new TicketActivityValues("Done.", null, null, false));

        (pass.StatusCode, resolve.StatusCode).ShouldBe((HttpStatusCode.NoContent, HttpStatusCode.NoContent));
        var ticket = await GetTicketAsync(client, id);
        ticket.Events.Select(e => (e.EventByName, e.EventDescription)).ShouldBe(
            [("HelpDesk User", "resolved the ticket"), ("Admin User", "passed the ticket to HelpDesk User at a priority of High"), ("Regular User", "created the ticket")]);
        (ticket.TicketStatusName, ticket.CurrentStatusSetByName, ticket.AssignedToName, ticket.Priority).ShouldBe(("Resolved", "HelpDesk User", "HelpDesk User", "High"));
        ticket.Subscribers.Order(StringComparer.Ordinal).ShouldBe(["Admin User", "HelpDesk User", "Regular User"]);
    }

    /// <summary>
    /// Every role against every activity of the workflow (BR-12), on a ticket in the state the row sets, owned and assigned as it says
    /// (<c>me</c>, <c>other</c> the regular user, or nobody): 204 where the original performs it, 403 where its <c>CheckSecurity</c> refuses
    /// it, and nothing written then.
    /// </summary>
    [Theory]
    [Trait("Item", "P-012")]
    [InlineData(Internal, 0, "me", null, "AddComment", HttpStatusCode.NoContent)]
    [InlineData(Internal, 0, "other", "other", "AddComment", HttpStatusCode.NoContent)]
    [InlineData(Internal, 0, "me", null, "ForceClose", HttpStatusCode.NoContent)]
    [InlineData(Internal, 0, "other", null, "ForceClose", HttpStatusCode.Forbidden)]
    [InlineData(Internal, 1, "me", "other", "SupplyMoreInfo", HttpStatusCode.NoContent)]
    [InlineData(Internal, 2, "me", "other", "Close", HttpStatusCode.NoContent)]
    [InlineData(Internal, 2, "other", "other", "Close", HttpStatusCode.Forbidden)]
    [InlineData(Internal, 3, "other", null, "ReOpen", HttpStatusCode.NoContent)]
    [InlineData(Internal, 0, "me", null, "TakeOver", HttpStatusCode.Forbidden)]
    [InlineData(Internal, 0, "me", null, "Assign", HttpStatusCode.Forbidden)]
    [InlineData(Internal, 0, "me", "other", "ReAssign", HttpStatusCode.Forbidden)]
    [InlineData(Internal, 0, "me", "me", "RequestMoreInfo", HttpStatusCode.Forbidden)]
    [InlineData(Internal, 0, "me", "me", "Resolve", HttpStatusCode.Forbidden)]
    [InlineData(Internal, 0, "me", "me", "Pass", HttpStatusCode.Forbidden)]
    [InlineData(Internal, 0, "me", "me", "GiveUp", HttpStatusCode.Forbidden)]
    [InlineData(Internal, 1, "me", "me", "CancelMoreInfo", HttpStatusCode.Forbidden)]
    [InlineData(Staff, 0, "other", null, "TakeOver", HttpStatusCode.NoContent)]
    [InlineData(Staff, 0, "other", null, "Assign", HttpStatusCode.NoContent)]
    [InlineData(Staff, 0, "other", null, "ReAssign", HttpStatusCode.Forbidden)]
    [InlineData(Staff, 0, "other", "other", "ReAssign", HttpStatusCode.NoContent)]
    [InlineData(Staff, 0, "other", "other", "Assign", HttpStatusCode.Forbidden)]
    [InlineData(Staff, 0, "other", "me", "TakeOver", HttpStatusCode.Forbidden)]
    [InlineData(Staff, 0, "other", "me", "RequestMoreInfo", HttpStatusCode.NoContent)]
    [InlineData(Staff, 0, "other", "me", "Resolve", HttpStatusCode.NoContent)]
    [InlineData(Staff, 0, "other", "me", "Pass", HttpStatusCode.NoContent)]
    [InlineData(Staff, 0, "other", "me", "GiveUp", HttpStatusCode.NoContent)]
    [InlineData(Staff, 0, "other", "me", "ForceClose", HttpStatusCode.NoContent)]
    [InlineData(Staff, 0, "other", "other", "Resolve", HttpStatusCode.Forbidden)]
    [InlineData(Staff, 0, "other", "other", "RequestMoreInfo", HttpStatusCode.Forbidden)]
    [InlineData(Staff, 0, "other", "other", "Pass", HttpStatusCode.Forbidden)]
    [InlineData(Staff, 0, "other", "other", "GiveUp", HttpStatusCode.Forbidden)]
    [InlineData(Staff, 0, "other", "other", "ForceClose", HttpStatusCode.Forbidden)]
    [InlineData(Staff, 0, "other", "other", "SupplyMoreInfo", HttpStatusCode.Forbidden)]
    [InlineData(Staff, 1, "other", "me", "CancelMoreInfo", HttpStatusCode.NoContent)]
    [InlineData(Staff, 1, "other", "other", "CancelMoreInfo", HttpStatusCode.Forbidden)]
    [InlineData(Staff, 1, "other", "me", "AddComment", HttpStatusCode.Forbidden)]
    [InlineData(Staff, 1, "other", "other", "SupplyMoreInfo", HttpStatusCode.NoContent)]
    [InlineData(Staff, 2, "other", "other", "Close", HttpStatusCode.Forbidden)]
    [InlineData(Staff, 2, "other", "other", "ReOpen", HttpStatusCode.NoContent)]
    [InlineData(Staff, 3, "other", null, "AddComment", HttpStatusCode.Forbidden)]
    [InlineData(Staff, 3, "other", null, "TakeOver", HttpStatusCode.Forbidden)]
    [InlineData(Staff, 0, "other", null, "ReOpen", HttpStatusCode.Forbidden)]
    [InlineData(Admin, 2, "other", "other", "Close", HttpStatusCode.NoContent)]
    [InlineData(Admin, 0, "other", null, "ForceClose", HttpStatusCode.NoContent)]
    [InlineData(Admin, 0, "other", null, "Resolve", HttpStatusCode.Forbidden)]
    [InlineData(Admin, 0, "other", "other", "Resolve", HttpStatusCode.NoContent)]
    [InlineData(Admin, 3, "other", null, "Close", HttpStatusCode.Forbidden)]
    [InlineData(Internal, 1, "me", null, "AddComment", HttpStatusCode.Forbidden)]
    [InlineData(Internal, 3, "me", null, "AddComment", HttpStatusCode.Forbidden)]
    [InlineData(Internal, 0, "me", null, "SupplyMoreInfo", HttpStatusCode.Forbidden)]
    [InlineData(Internal, 2, "me", null, "SupplyMoreInfo", HttpStatusCode.Forbidden)]
    [InlineData(Internal, 0, "me", null, "ReOpen", HttpStatusCode.Forbidden)]
    [InlineData(Internal, 1, "me", null, "ForceClose", HttpStatusCode.NoContent)]
    [InlineData(Internal, 2, "me", null, "ForceClose", HttpStatusCode.Forbidden)]
    [InlineData(Internal, 3, "me", null, "ForceClose", HttpStatusCode.Forbidden)]
    [InlineData(Staff, 2, "me", "other", "Close", HttpStatusCode.NoContent)]
    [InlineData(Staff, 2, "other", null, "AddComment", HttpStatusCode.Forbidden)]
    [InlineData(Staff, 3, "other", null, "ReOpen", HttpStatusCode.NoContent)]
    [InlineData(Staff, 2, "other", null, "TakeOver", HttpStatusCode.NoContent)]
    [InlineData(Staff, 2, "other", null, "Assign", HttpStatusCode.NoContent)]
    [InlineData(Staff, 1, "other", "me", "Pass", HttpStatusCode.NoContent)]
    [InlineData(Staff, 2, "other", "me", "GiveUp", HttpStatusCode.NoContent)]
    [InlineData(Staff, 1, "other", "me", "Resolve", HttpStatusCode.Forbidden)]
    [InlineData(Staff, 2, "other", "me", "RequestMoreInfo", HttpStatusCode.Forbidden)]
    [InlineData(Staff, 3, "other", "me", "ForceClose", HttpStatusCode.Forbidden)]
    public Task Each_role_may_use_an_activity_only_where_the_ticket_allows_it(
        string userName, int status, string owner, string? assignedTo, string activity, HttpStatusCode expected) =>
        PostOnTicketCAsync(userName, status, owner, assignedTo, activity, expected, DemoData.AdminUser);

    /// <summary>
    /// The administrator against each of the 13 activities (BR-12): allowed what the ticket allows them and, acting as the owner, what it
    /// allows its owner (<c>TdDomainSecurityProviderBase.GetValidTicketActivities</c>, <c>Ticket.GetAvailableActivites</c>), on each status;
    /// refused the rest, with nothing written. The owner is the regular user unless the row says <c>me</c>.
    /// </summary>
    [Theory]
    [Trait("Item", "P-012")]
    [InlineData(0, "other", null, "AddComment", HttpStatusCode.NoContent)]
    [InlineData(1, "other", null, "SupplyMoreInfo", HttpStatusCode.NoContent)]
    [InlineData(0, "other", "me", "RequestMoreInfo", HttpStatusCode.NoContent)]
    [InlineData(1, "other", "me", "CancelMoreInfo", HttpStatusCode.NoContent)]
    [InlineData(1, "other", "other", "CancelMoreInfo", HttpStatusCode.NoContent)]
    [InlineData(0, "other", "me", "Resolve", HttpStatusCode.NoContent)]
    [InlineData(2, "me", null, "Close", HttpStatusCode.NoContent)]
    [InlineData(3, "other", null, "ReOpen", HttpStatusCode.NoContent)]
    [InlineData(2, "other", "other", "ReOpen", HttpStatusCode.NoContent)]
    [InlineData(0, "other", "me", "TakeOver", HttpStatusCode.NoContent)]
    [InlineData(0, "other", null, "Assign", HttpStatusCode.NoContent)]
    [InlineData(0, "other", "me", "ReAssign", HttpStatusCode.NoContent)]
    [InlineData(2, "other", "other", "Pass", HttpStatusCode.NoContent)]
    [InlineData(0, "other", "other", "GiveUp", HttpStatusCode.NoContent)]
    [InlineData(1, "other", "me", "ForceClose", HttpStatusCode.NoContent)]
    [InlineData(1, "other", "me", "AddComment", HttpStatusCode.Forbidden)]
    [InlineData(0, "other", null, "SupplyMoreInfo", HttpStatusCode.Forbidden)]
    [InlineData(1, "other", "me", "RequestMoreInfo", HttpStatusCode.Forbidden)]
    [InlineData(0, "other", "me", "CancelMoreInfo", HttpStatusCode.Forbidden)]
    [InlineData(2, "other", "other", "Resolve", HttpStatusCode.Forbidden)]
    [InlineData(0, "other", "other", "Close", HttpStatusCode.Forbidden)]
    [InlineData(0, "other", null, "ReOpen", HttpStatusCode.Forbidden)]
    [InlineData(3, "other", null, "TakeOver", HttpStatusCode.Forbidden)]
    [InlineData(0, "other", "other", "Assign", HttpStatusCode.Forbidden)]
    [InlineData(0, "other", null, "ReAssign", HttpStatusCode.Forbidden)]
    [InlineData(0, "other", null, "Pass", HttpStatusCode.Forbidden)]
    [InlineData(3, "other", "other", "GiveUp", HttpStatusCode.Forbidden)]
    [InlineData(2, "me", "me", "ForceClose", HttpStatusCode.Forbidden)]
    public Task The_administrator_may_use_each_activity_where_the_ticket_allows_it_or_its_owner(
        int status, string owner, string? assignedTo, string activity, HttpStatusCode expected) =>
        PostOnTicketCAsync(Admin, status, owner, assignedTo, activity, expected, DemoData.StaffUser);

    /// <summary>
    /// A user whose account is still pending (TdPendingUsers only) is refused every activity's form and post, on every status, and nothing
    /// is written: the original's <c>TdAuthorize</c> on <c>TicketActivityController</c> admits only the ticket users and sends a signed-in
    /// user it refuses to Access denied; the API answers 403.
    /// </summary>
    [Theory]
    [Trait("Item", "P-012")]
    [InlineData(0, "AddComment")]
    [InlineData(0, "TakeOver")]
    [InlineData(0, "ForceClose")]
    [InlineData(1, "SupplyMoreInfo")]
    [InlineData(2, "Close")]
    [InlineData(3, "ReOpen")]
    [InlineData(1, "CancelMoreInfo")]
    [InlineData(0, "RequestMoreInfo")]
    [InlineData(0, "Resolve")]
    [InlineData(0, "Assign")]
    [InlineData(0, "ReAssign")]
    [InlineData(0, "Pass")]
    [InlineData(0, "GiveUp")]
    public async Task A_pending_user_is_refused_every_activity(int status, string activity)
    {
        var id = await TicketIdAsync("Test Ticket C");
        await SeedDatabase.ExecuteAsync(api, $"""
            UPDATE dbo.Tickets SET TicketStatus = {status},
                Owner = (SELECT Id FROM dbo.IdentityUsers WHERE UserName = N'{Pending}'), AssignedTo = NULL
            WHERE TicketId = {id};
            """);
        using var client = await SignedInClientAsync(Pending);

        using var get = await client.GetAsync($"/api/ticket/{id}/activity/{activity}");
        using var post = await client.PostAsJsonAsync($"/api/ticket/{id}/activity/{activity}", new TicketActivityValues("A comment.", null, null, true));

        (get.StatusCode, post.StatusCode).ShouldBe((HttpStatusCode.Forbidden, HttpStatusCode.Forbidden));
        var events = await SeedDatabase.LinesAsync(api, $"SELECT CONVERT(nvarchar(10), COUNT(*)) FROM dbo.TicketEvents WHERE TicketId = {id};");
        events.Single().ShouldBe("1");
    }

    private async Task PostOnTicketCAsync(string userName, int status, string owner, string? assignedTo, string activity, HttpStatusCode expected, string assignTo)
    {
        var id = await TicketIdAsync("Test Ticket C");
        await SeedDatabase.ExecuteAsync(api, $"""
            DECLARE @me nvarchar(128) = (SELECT Id FROM dbo.IdentityUsers WHERE UserName = N'{userName}');
            UPDATE dbo.Tickets SET TicketStatus = {status},
                Owner = CASE N'{owner}' WHEN N'me' THEN @me ELSE N'{DemoData.RegularUser}' END,
                AssignedTo = CASE N'{assignedTo}' WHEN N'me' THEN @me WHEN N'other' THEN N'{DemoData.RegularUser}' ELSE NULL END
            WHERE TicketId = {id};
            """);
        using var client = await SignedInClientAsync(userName);

        using var response = await client.PostAsJsonAsync($"/api/ticket/{id}/activity/{activity}", new TicketActivityValues("A comment.", assignTo, null, true));

        response.StatusCode.ShouldBe(expected);
        var events = await SeedDatabase.LinesAsync(api, $"SELECT CONVERT(nvarchar(10), COUNT(*)) FROM dbo.TicketEvents WHERE TicketId = {id};");
        events.Single().ShouldBe(expected == HttpStatusCode.NoContent ? "2" : "1");
    }

    /// <summary>
    /// An activity's form: its button's label, whether its comment is required, the editor of the settings, and for a change of assignment
    /// the help desk but the assignee and the priorities with the ticket's own (<c>_ChangeAssignment.cshtml</c>).
    /// </summary>
    [Fact]
    [Trait("Item", "P-012")]
    public async Task The_form_of_an_activity_offers_what_it_needs()
    {
        using var client = await SignedInClientAsync(Staff);
        var unassigned = await TicketIdAsync("Test Unassigned Ticket");
        var assigned = await TicketIdAsync("Test Ticket A");

        var assign = await GetFormAsync(client, unassigned, "Assign");
        var reassign = await GetFormAsync(client, assigned, "ReAssign");
        var comment = await GetFormAsync(client, assigned, "AddComment");

        assign.ShouldBe(assign with { Activity = "Assign", DisplayName = "Assign", CommentRequired = false, IsHtml = true, Priority = "Low" });
        assign.AssignedUsers.ShouldBe([new UserOptionDto(DemoData.AdminUser, "Admin User"), new UserOptionDto(DemoData.StaffUser, "HelpDesk User")]);
        assign.Priorities.ShouldBe(["High", "Medium", "Low"]);
        reassign.AssignedUsers.ShouldBe([new UserOptionDto(DemoData.StaffUser, "HelpDesk User")]);
        (comment.DisplayName, comment.CommentRequired, comment.AssignedUsers, comment.Priorities).ShouldBe(("Comment", true, (UserOptionDto[]?)null, (string[]?)null));
    }

    /// <summary>A ticket that does not exist, or an activity this item does not port or that does not exist, is not found.</summary>
    [Theory]
    [Trait("Item", "P-012")]
    [InlineData("/api/ticket/999999/activity/AddComment", "No ticket 999999.")]
    [InlineData("/api/ticket/{id}/activity/ModifyAttachments", "No activity ModifyAttachments.")]
    [InlineData("/api/ticket/{id}/activity/Nothing", "No activity Nothing.")]
    public async Task A_ticket_or_an_activity_that_does_not_exist_is_not_found(string route, string title)
    {
        using var client = await SignedInClientAsync(Staff);
        var url = route.Replace("{id}", (await TicketIdAsync("Test Ticket A")).ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal);

        using var get = await client.GetAsync(url);
        using var post = await client.PostAsJsonAsync(url, new TicketActivityValues("x", null, null, false));

        (get.StatusCode, post.StatusCode).ShouldBe((HttpStatusCode.NotFound, HttpStatusCode.NotFound));
        (await post.Content.ReadAsStringAsync()).ShouldContain($"\"title\":\"{title}\"");
    }

    private static async Task<TicketDto> GetTicketAsync(HttpClient client, int id)
    {
        using var response = await client.GetAsync($"/api/ticket/{id}");
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<TicketDto>())!;
    }

    private static async Task<TicketActivityFormDto> GetFormAsync(HttpClient client, int id, string activity)
    {
        using var response = await client.GetAsync($"/api/ticket/{id}/activity/{activity}");
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<TicketActivityFormDto>())!;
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
