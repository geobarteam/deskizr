using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Contracts.Tickets;
using Deskizr.Contracts.Users;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// Roadmap item P-013 on the API, through its real entry point and container on a real database the demo data was seeded into: Edit's form
/// and its post (<c>TicketActivityController.LoadActivity</c> and <c>EditTicketInfo</c>, <c>TicketActionManager.EditTicketInfo</c>), each field
/// changed only as the user's role and the application's permissions allow (BR-12: every permission setting against each field it rules,
/// and who may use Edit at all). The in-process twin of <c>TicketEditParityTests</c>, for the mutation check. Each test puts the tickets, their
/// tags and the settings back as it found them.
/// </summary>
public sealed class TicketDeskTicketEditApiTests(ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskTicketEditApiTests> api)
    : IClassFixture<ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskTicketEditApiTests>>, IAsyncLifetime
{
    private const string Staff = "staff@example.com";
    private const string Admin = "admin@example.com";
    private const string Internal = "p013-internal@example.com";
    private const string Regular = "user@example.com";
    private const string Pending = "p013-pending@example.com";
    private const string DefaultPermissions = """{"AllowInternalUsersToEditPriority":false,"AllowInternalUsersToEditTags":true,"AllowInternalUsersToSetAssigned":false,"AllowInternalUsersToSetOwner":false}""";
    private const string AllPermissions = """{"AllowInternalUsersToEditPriority":true,"AllowInternalUsersToEditTags":true,"AllowInternalUsersToSetAssigned":true,"AllowInternalUsersToSetOwner":true}""";
    private const string NoPermissions = """{"AllowInternalUsersToEditPriority":false,"AllowInternalUsersToEditTags":false,"AllowInternalUsersToSetAssigned":false,"AllowInternalUsersToSetOwner":false}""";

    private WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program>? _host;

    private WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program> Host => _host!;

    public async Task InitializeAsync()
    {
        _host = api.WithWebHostBuilder(builder => builder.UseSetting("TicketDesk:DemoModeEnabled", "true"));
        _ = _host.Server; // The start seeds the demo data: the tickets and the demo users.
        api.Clock.Advance(TimeSpan.FromDays(1)); // The edits come after the seeded events.
        await SeedDatabase.ExecuteAsync(api, $"""
            IF OBJECT_ID(N'dbo.p013_Tickets', N'U') IS NOT NULL DROP TABLE dbo.p013_Tickets;
            IF OBJECT_ID(N'dbo.p013_Tags', N'U') IS NOT NULL DROP TABLE dbo.p013_Tags;
            SELECT * INTO dbo.p013_Tickets FROM dbo.Tickets;
            SELECT TicketId, TagName INTO dbo.p013_Tags FROM dbo.TicketTags;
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
        await SeedDatabase.ExecuteAsync(api, $"""
            DELETE FROM dbo.TicketEvents WHERE ForActivity NOT IN (32768, 65536);
            DELETE FROM dbo.TicketSubscribers;
            UPDATE t SET t.ProjectId = s.ProjectId, t.Title = s.Title, t.TicketType = s.TicketType, t.Category = s.Category, t.Priority = s.Priority,
                t.TagList = s.TagList, t.Owner = s.Owner, t.AssignedTo = s.AssignedTo, t.Details = s.Details, t.IsHtml = s.IsHtml,
                t.EstimatedDuration = s.EstimatedDuration, t.ActualDuration = s.ActualDuration, t.DueDate = s.DueDate, t.TargetDate = s.TargetDate,
                t.ResolutionDate = s.ResolutionDate, t.TicketStatus = s.TicketStatus, t.LastUpdateBy = s.LastUpdateBy, t.LastUpdateDate = s.LastUpdateDate
            FROM dbo.Tickets t JOIN dbo.p013_Tickets s ON s.TicketId = t.TicketId;
            DELETE FROM dbo.TicketTags;
            INSERT INTO dbo.TicketTags (TicketId, TagName) SELECT TicketId, TagName FROM dbo.p013_Tags;
            DROP TABLE dbo.p013_Tickets;
            DROP TABLE dbo.p013_Tags;
            UPDATE dbo.ApplicationSettings SET PermissionsSettingsJson = N'{DefaultPermissions}';
            """);
        if (_host is not null)
        {
            await _host.DisposeAsync();
        }
    }

    /// <summary>
    /// A help desk user's form: the ticket's values, the projects (more than one), the settings' lists, the priorities, the tags, every ticket
    /// user as owner by display name, the ticket's own editor for the details (<c>_EditTicketInfo.cshtml</c>, <c>TicketExtensions.cs:89-176</c>).
    /// </summary>
    [Fact]
    [Trait("Item", "P-013")]
    public async Task The_form_of_a_help_desk_user_holds_the_ticket_and_its_lists()
    {
        using var client = await SignedInClientAsync(Staff);
        var id = await TicketIdAsync("Test Ticket A");
        await SeedDatabase.ExecuteAsync(api, $"UPDATE dbo.Tickets SET DueDate = '2026-12-24T00:00:00+01:00', EstimatedDuration = 2.5, IsHtml = 1 WHERE TicketId = {id};");

        var form = (await GetFormAsync(client, id)).Edit!;

        (form.IsMultiProject, form.Title, form.TicketType, form.Category, form.Priority, form.DueDate, form.TargetDate, form.EstimatedDuration, form.ActualDuration, form.IsHtml, form.Owner)
            .ShouldBe((true, "Test Ticket A", "Problem", "Software", (string?)"Low", "12/24/2026", string.Empty, "2.50", string.Empty, true, DemoData.RegularUser));
        form.Projects.Select(project => project.ProjectName).ShouldBe(["Default", "NullSoft"]);
        form.ProjectId.ShouldBe(form.Projects[0].ProjectId);
        form.TicketTypes.ShouldBe(["Problem", "Question", "Request"]);
        form.Categories.ShouldBe(["Software", "Hardware", "Network"]);
        form.Priorities.ShouldBe(["High", "Medium", "Low"]);
        form.Tags.ShouldBe(["test", "moretest"]);
        form.Details.ShouldStartWith("Lorem ipsum dolor sit amet");
        form.Owners!.Select(owner => owner.DisplayName).ShouldBe(["Admin User", "HelpDesk User", "Internal User", "Regular User"]);
    }

    /// <summary>Only Edit's form holds Edit's fields (written after the code, for the mutation check).</summary>
    [Fact]
    [Trait("Item", "P-013")]
    public async Task Another_activity_s_form_holds_no_edit_fields()
    {
        using var client = await SignedInClientAsync(Staff);
        var id = await TicketIdAsync("Test Ticket A");

        using var response = await client.GetAsync($"/api/ticket/{id}/activity/AddComment");

        (await response.Content.ReadFromJsonAsync<TicketActivityFormDto>())!.Edit.ShouldBeNull();
    }

    /// <summary>A ticket without tags offers an empty tag list to a user who may edit tags (written after the code, for the mutation check).</summary>
    [Fact]
    [Trait("Item", "P-013")]
    public async Task A_ticket_without_tags_offers_none()
    {
        using var client = await SignedInClientAsync(Staff);
        var id = await TicketIdAsync("Test Ticket A");
        await SeedDatabase.ExecuteAsync(api, $"UPDATE dbo.Tickets SET TagList = NULL WHERE TicketId = {id};");

        var form = (await GetFormAsync(client, id)).Edit!;

        form.Tags.ShouldBe([]);
    }

    /// <summary>
    /// What the form offers by role and permission (BR-12): the priority list to the help desk or by <c>AllowInternalUsersToEditPriority</c>,
    /// the tags to the help desk or by <c>AllowInternalUsersToEditTags</c>, the owners to the help desk or by <c>AllowInternalUsersToSetOwner</c>.
    /// </summary>
    [Theory]
    [Trait("Item", "P-013")]
    [InlineData(Staff, NoPermissions, true, true, true)]
    [InlineData(Internal, DefaultPermissions, false, true, false)]
    [InlineData(Internal, AllPermissions, true, true, true)]
    [InlineData(Internal, NoPermissions, false, false, false)]
    [InlineData(Internal, """{"AllowInternalUsersToEditPriority":true,"AllowInternalUsersToEditTags":false,"AllowInternalUsersToSetAssigned":false,"AllowInternalUsersToSetOwner":false}""", true, false, false)]
    [InlineData(Internal, """{"AllowInternalUsersToEditPriority":false,"AllowInternalUsersToEditTags":false,"AllowInternalUsersToSetAssigned":false,"AllowInternalUsersToSetOwner":true}""", false, false, true)]
    public async Task The_form_offers_what_the_role_and_the_permissions_allow(string userName, string permissions, bool priorities, bool tags, bool owners)
    {
        var id = await TicketIdAsync("Test Ticket A");
        await SetPermissionsAsync(permissions);
        await OwnAsync(id, Internal);
        using var client = await SignedInClientAsync(userName);

        var form = (await GetFormAsync(client, id)).Edit!;

        (form.Priorities is not null, form.Tags is not null, form.Owners is not null).ShouldBe((priorities, tags, owners));
    }

    /// <summary>
    /// Every field changed is saved and listed in the event after the comment, in the original's order and words (<c>TicketActionManager.cs:137-227</c>);
    /// the tags' rows follow the original's save (the tag kept gets a second row, the tag removed loses its row, the tag added gets none); the
    /// owner, the old owner and the assignee are subscribed; who updated the ticket is recorded.
    /// </summary>
    [Fact]
    [Trait("Item", "P-013")]
    public async Task Every_change_is_saved_and_listed_in_the_event()
    {
        using var client = await SignedInClientAsync(Staff);
        var id = await TicketIdAsync("Test Ticket A");
        await AssignAsync(id, DemoData.StaffUser);
        var nullSoft = int.Parse((await SeedDatabase.LinesAsync(api, "SELECT CONVERT(nvarchar(10), ProjectId) FROM dbo.Projects WHERE ProjectName = N'NullSoft';")).Single(), System.Globalization.CultureInfo.InvariantCulture);

        using var response = await PostAsync(client, id, "Updated.", new TicketEditValues(
            nullSoft, "Printer jams", "Request", "Network", "High", "test,printer", "12/24/2026", string.Empty, string.Empty, "3", "1",
            "The printer on the second floor jams.", DemoData.AdminUser));

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await SeedDatabase.LinesAsync(api, $"SELECT EventDescription + '|' + Comment + '|' + CONVERT(nvarchar(10), IsHtml) + '|' + EventBy FROM dbo.TicketEvents WHERE TicketId = {id} AND ForActivity = 16384;"))
            .ShouldBe([
                "modified ticket|Updated.\r\n<dl><dt>\r\nChanges:\r\n</dt>\r\n<dd>    Title</dd>\r\n<dd>    Project: from \"Default\" to \"NullSoft\"</dd>\r\n<dd>    Details</dd>\r\n" +
                "<dd>    Tags</dd>\r\n<dd>    Priority: from \"Low\" to \"High\"</dd>\r\n<dd>    Due Date: from \"\" to \"12/24/2026\"</dd>\r\n<dd>    Type: from \"Problem\" to \"Request\"</dd>\r\n" +
                "<dd>    Category: from \"Software\" to \"Network\"</dd>\r\n<dd>    Estimated Duration: from \"\" to \"3\"</dd>\r\n<dd>    Actual Duration: from \"\" to \"1\"</dd>\r\n" +
                "<dd>    Owner: from \"Regular User\" to \"Admin User\"</dd>\r\n</dl>\r\n|0|" + DemoData.StaffUser,
            ]);
        (await SeedDatabase.LinesAsync(api, $"SELECT CONCAT(ProjectId, '|', Title, '|', TicketType, '|', Category, '|', Priority, '|', TagList, '|', Owner, '|', EstimatedDuration, '|', ActualDuration, '|', Details, '|', CONVERT(nvarchar(10), DueDate, 23), '|', LastUpdateBy) FROM dbo.Tickets WHERE TicketId = {id};"))
            .ShouldBe([$"{nullSoft}|Printer jams|Request|Network|High|test,printer|{DemoData.AdminUser}|3.00|1.00|The printer on the second floor jams.|2026-12-24|{DemoData.StaffUser}"]);
        (await SeedDatabase.LinesAsync(api, $"SELECT TagName FROM dbo.TicketTags WHERE TicketId = {id} ORDER BY TagName;")).ShouldBe(["test", "test"]);
        (await SeedDatabase.LinesAsync(api, $"SELECT SubscriberId FROM dbo.TicketSubscribers WHERE TicketId = {id} ORDER BY SubscriberId;"))
            .ShouldBe(new[] { DemoData.RegularUser, DemoData.AdminUser, DemoData.StaffUser }.Order(StringComparer.Ordinal));
    }

    /// <summary>
    /// The values as the ticket holds them change nothing and list nothing: the event holds the comment and an empty list (<c>TicketActionManager.cs:137-142, 225</c>).
    /// A date that is not one is listed as typed and leaves the date as it was (<c>Ticket.DueDateAsString</c>); all tags removed leave an empty list and no row.
    /// </summary>
    [Fact]
    [Trait("Item", "P-013")]
    public async Task Values_as_they_are_list_nothing_and_a_date_that_is_none_is_listed_but_not_set()
    {
        using var client = await SignedInClientAsync(Staff);
        var id = await TicketIdAsync("Test Ticket A");
        await AssignAsync(id, DemoData.StaffUser);
        var form = (await GetFormAsync(client, id)).Edit!;
        var unchanged = new TicketEditValues(
            form.ProjectId, form.Title, form.TicketType, form.Category, form.Priority, "test,moretest", form.DueDate, form.TargetDate, form.ResolutionDate,
            form.EstimatedDuration, form.ActualDuration, form.Details, form.Owner);

        using var first = await PostAsync(client, id, null, unchanged);
        api.Clock.Advance(TimeSpan.FromMinutes(1));
        using var second = await PostAsync(client, id, null, unchanged with { TagList = string.Empty, TargetDate = "soon" });

        (first.StatusCode, second.StatusCode).ShouldBe((HttpStatusCode.NoContent, HttpStatusCode.NoContent));
        (await SeedDatabase.LinesAsync(api, $"SELECT Comment FROM dbo.TicketEvents WHERE TicketId = {id} AND ForActivity = 16384 ORDER BY EventId;")).ShouldBe([
            "\r\n<dl><dt>\r\nChanges:\r\n</dt>\r\n</dl>\r\n",
            "\r\n<dl><dt>\r\nChanges:\r\n</dt>\r\n<dd>    Tags</dd>\r\n<dd>    Target Date: from \"\" to \"soon\"</dd>\r\n</dl>\r\n",
        ]);
        (await SeedDatabase.LinesAsync(api, $"SELECT CONCAT('[', TagList, ']', TargetDate) FROM dbo.Tickets WHERE TicketId = {id};")).ShouldBe(["[]"]);
        (await SeedDatabase.LinesAsync(api, $"SELECT TagName FROM dbo.TicketTags WHERE TicketId = {id};")).ShouldBeEmpty();
    }

    /// <summary>
    /// BR-12, each permission against the field it rules, on the post: an internal user changes the priority only with
    /// <c>AllowInternalUsersToEditPriority</c>, the tags only with <c>AllowInternalUsersToEditTags</c>, and never the owner, whatever
    /// <c>AllowInternalUsersToSetOwner</c> says (<c>TicketActionManager.cs:163-172, 220-224</c>); the help desk changes all three without any.
    /// </summary>
    [Theory]
    [Trait("Item", "P-013")]
    [InlineData(Internal, NoPermissions, "Low|test,moretest|internal")]
    [InlineData(Internal, AllPermissions, "High|printer|internal")]
    [InlineData(Internal, """{"AllowInternalUsersToEditPriority":true,"AllowInternalUsersToEditTags":false,"AllowInternalUsersToSetAssigned":false,"AllowInternalUsersToSetOwner":false}""", "High|test,moretest|internal")]
    [InlineData(Internal, """{"AllowInternalUsersToEditPriority":false,"AllowInternalUsersToEditTags":true,"AllowInternalUsersToSetAssigned":false,"AllowInternalUsersToSetOwner":true}""", "Low|printer|internal")]
    [InlineData(Staff, NoPermissions, "High|printer|admin")]
    public async Task Each_permission_decides_whether_its_field_changes(string userName, string permissions, string expected)
    {
        var id = await TicketIdAsync("Test Ticket A");
        await SetPermissionsAsync(permissions);
        await OwnAsync(id, Internal);
        await AssignAsync(id, DemoData.StaffUser);
        using var client = await SignedInClientAsync(userName);
        var form = (await GetFormAsync(client, id)).Edit!;

        using var response = await PostAsync(client, id, null, new TicketEditValues(
            form.ProjectId, form.Title, form.TicketType, form.Category, "High", "printer", form.DueDate, form.TargetDate, form.ResolutionDate,
            form.EstimatedDuration, form.ActualDuration, form.Details, DemoData.AdminUser));

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await SeedDatabase.LinesAsync(api, $"SELECT CONCAT(t.Priority, '|', t.TagList, '|', CASE t.Owner WHEN N'{DemoData.AdminUser}' THEN 'admin' ELSE 'internal' END) FROM dbo.Tickets t WHERE t.TicketId = {id};"))
            .ShouldBe([expected]);
    }

    /// <summary>
    /// Who may use Edit (BR-12, <c>Ticket.GetAvailableActivites</c>: an open ticket its owner or its assignee edits; an administrator also as
    /// the owner): 204, or 403 and nothing written; a pending user is refused.
    /// </summary>
    [Theory]
    [Trait("Item", "P-013")]
    [InlineData(Internal, 0, "me", null, HttpStatusCode.NoContent)]
    [InlineData(Internal, 1, "me", null, HttpStatusCode.NoContent)]
    [InlineData(Internal, 0, "other", "me", HttpStatusCode.NoContent)]
    [InlineData(Internal, 0, "other", null, HttpStatusCode.Forbidden)]
    [InlineData(Internal, 2, "me", null, HttpStatusCode.Forbidden)]
    [InlineData(Internal, 3, "me", null, HttpStatusCode.Forbidden)]
    [InlineData(Staff, 0, "other", "me", HttpStatusCode.NoContent)]
    [InlineData(Staff, 0, "other", "other", HttpStatusCode.Forbidden)]
    [InlineData(Staff, 2, "other", "me", HttpStatusCode.Forbidden)]
    [InlineData(Admin, 0, "other", null, HttpStatusCode.NoContent)]
    [InlineData(Admin, 2, "other", "me", HttpStatusCode.Forbidden)]
    [InlineData(Pending, 0, "me", "me", HttpStatusCode.Forbidden)]
    public async Task Edit_is_allowed_only_to_the_owner_or_the_assignee_of_an_open_ticket(string userName, int status, string owner, string? assignedTo, HttpStatusCode expected)
    {
        var id = await TicketIdAsync("Test Ticket C");
        var other = userName == Regular ? Staff : Regular;
        await SeedDatabase.ExecuteAsync(api, $"""
            DECLARE @me nvarchar(128) = (SELECT Id FROM dbo.IdentityUsers WHERE UserName = N'{userName}');
            DECLARE @other nvarchar(128) = (SELECT Id FROM dbo.IdentityUsers WHERE UserName = N'{other}');
            UPDATE dbo.Tickets SET TicketStatus = {status},
                Owner = CASE N'{owner}' WHEN N'me' THEN @me ELSE @other END,
                AssignedTo = CASE N'{assignedTo}' WHEN N'me' THEN @me WHEN N'other' THEN @other ELSE NULL END
            WHERE TicketId = {id};
            """);
        using var client = await SignedInClientAsync(userName);
        var ticket = (await SeedDatabase.LinesAsync(api, $"SELECT CONCAT(ProjectId, '|', Owner, '|', TagList) FROM dbo.Tickets WHERE TicketId = {id};")).Single().Split('|');

        using var response = await PostAsync(client, id, null, new TicketEditValues(
            int.Parse(ticket[0], System.Globalization.CultureInfo.InvariantCulture), "Changed", "Problem", "Software", "Low", ticket[2],
            string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, "Some details.", ticket[1]));

        response.StatusCode.ShouldBe(expected);
        (await SeedDatabase.LinesAsync(api, $"SELECT CONVERT(nvarchar(10), COUNT(*)) FROM dbo.TicketEvents WHERE TicketId = {id};"))
            .ShouldBe([expected == HttpStatusCode.NoContent ? "2" : "1"]);
    }

    /// <summary>
    /// What the original's save refuses changes nothing: a required field emptied fails its entity validation (no message reaches the form),
    /// a duration that is no number fails the binding with its message at the field (<c>TicketActivityController.cs:277-302</c>).
    /// </summary>
    [Theory]
    [Trait("Item", "P-013")]
    [InlineData("Title", "", null)]
    [InlineData("TicketType", "", null)]
    [InlineData("Category", "", null)]
    [InlineData("Details", "<p><br></p>", null)]
    [InlineData("EstimatedDuration", "abc", "The value 'abc' is invalid.")]
    [InlineData("ActualDuration", "1x", "The value '1x' is invalid.")]
    public async Task A_value_the_save_refuses_changes_nothing(string field, string value, string? message)
    {
        using var client = await SignedInClientAsync(Staff);
        var id = await TicketIdAsync("Test Ticket A");
        await AssignAsync(id, DemoData.StaffUser);
        var form = (await GetFormAsync(client, id)).Edit!;
        var values = new TicketEditValues(
            form.ProjectId, field == "Title" ? value : "Changed", field == "TicketType" ? value : form.TicketType, field == "Category" ? value : form.Category,
            form.Priority, "test,moretest", form.DueDate, form.TargetDate, form.ResolutionDate, field == "EstimatedDuration" ? value : form.EstimatedDuration,
            field == "ActualDuration" ? value : form.ActualDuration, field == "Details" ? value : form.Details, form.Owner);

        using var response = await PostAsync(client, id, null, values);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadAsStringAsync();
        body.ShouldContain(message is null ? "\"errors\":{\"\":[\"The ticket could not be saved.\"]}" : $"\"errors\":{{\"{field}\":[\"{message}\"]}}");
        (await SeedDatabase.LinesAsync(api, $"SELECT Title FROM dbo.Tickets WHERE TicketId = {id};")).ShouldBe(["Test Ticket A"]);
        (await SeedDatabase.LinesAsync(api, $"SELECT CONVERT(nvarchar(10), COUNT(*)) FROM dbo.TicketEvents WHERE TicketId = {id};")).ShouldBe(["1"]);
    }

    [Fact]
    public async Task Both_durations_refused_together_name_each_field_with_its_message()
    {
        using var client = await SignedInClientAsync(Staff);
        var id = await TicketIdAsync("Test Ticket A");
        await AssignAsync(id, DemoData.StaffUser);
        var form = (await GetFormAsync(client, id)).Edit!;
        var values = new TicketEditValues(
            form.ProjectId, "Changed", form.TicketType, form.Category, form.Priority, "test,moretest", form.DueDate, form.TargetDate, form.ResolutionDate,
            "abc", "1x", form.Details, form.Owner);

        using var response = await PostAsync(client, id, null, values);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = (await response.Content.ReadFromJsonAsync<ValidationProblemDetails>())!;
        problem.Errors.OrderBy(error => error.Key, StringComparer.Ordinal).Select(error => $"{error.Key}: {string.Join(" | ", error.Value)}")
            .ShouldBe(["ActualDuration: The value '1x' is invalid.", "EstimatedDuration: The value 'abc' is invalid."]);
        (await SeedDatabase.LinesAsync(api, $"SELECT Title FROM dbo.Tickets WHERE TicketId = {id};")).ShouldBe(["Test Ticket A"]);
        (await SeedDatabase.LinesAsync(api, $"SELECT CONVERT(nvarchar(10), COUNT(*)) FROM dbo.TicketEvents WHERE TicketId = {id};")).ShouldBe(["1"]);
    }

    [Fact]
    public async Task An_edit_without_an_owner_is_refused_as_the_save_refuses_it()
    {
        using var client = await SignedInClientAsync(Staff);
        var id = await TicketIdAsync("Test Ticket A");
        await AssignAsync(id, DemoData.StaffUser);
        var form = (await GetFormAsync(client, id)).Edit!;
        var values = new TicketEditValues(
            form.ProjectId, "Changed", form.TicketType, form.Category, form.Priority, "test,moretest", form.DueDate, form.TargetDate, form.ResolutionDate,
            form.EstimatedDuration, form.ActualDuration, form.Details, null);

        using var response = await PostAsync(client, id, null, values);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).ShouldContain("\"errors\":{\"\":[\"The ticket could not be saved.\"]}");
        (await SeedDatabase.LinesAsync(api, $"SELECT Title FROM dbo.Tickets WHERE TicketId = {id};")).ShouldBe(["Test Ticket A"]);
    }

    private Task SetPermissionsAsync(string permissions) =>
        SeedDatabase.ExecuteAsync(api, $"UPDATE dbo.ApplicationSettings SET PermissionsSettingsJson = N'{permissions}';");

    private Task OwnAsync(int id, string userName) =>
        SeedDatabase.ExecuteAsync(api, $"UPDATE dbo.Tickets SET Owner = (SELECT Id FROM dbo.IdentityUsers WHERE UserName = N'{userName}') WHERE TicketId = {id};");

    private Task AssignAsync(int id, string userId) =>
        SeedDatabase.ExecuteAsync(api, $"UPDATE dbo.Tickets SET AssignedTo = N'{userId}' WHERE TicketId = {id};");

    private static Task<HttpResponseMessage> PostAsync(HttpClient client, int id, string? comment, TicketEditValues values) =>
        client.PostAsJsonAsync($"/api/ticket/{id}/activity/EditTicketInfo", new TicketActivityValues(comment, null, null, false, values));

    private static async Task<TicketActivityFormDto> GetFormAsync(HttpClient client, int id)
    {
        using var response = await client.GetAsync($"/api/ticket/{id}/activity/EditTicketInfo");
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var form = (await response.Content.ReadFromJsonAsync<TicketActivityFormDto>())!;
        (form.Activity, form.DisplayName, form.CommentRequired).ShouldBe(("EditTicketInfo", "Edit", false));
        return form;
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
