using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Contracts.Tickets;
using Deskizr.Contracts.Users;
using Microsoft.AspNetCore.Mvc.Testing;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// Roadmap item P-011 on the API, through its real entry point and container on a real database the demo data was seeded into: the new
/// ticket form and its post (<c>TicketDesk.Web.Client/Controllers/TicketController.cs:61-116, 171-193</c>, <c>Views/Ticket/New.cshtml</c>,
/// <c>TdDomainContext.cs:355-392</c>), for the ticket users only (every role against both actions). The in-process twin of
/// <c>NewTicketParityTests</c>, for the mutation check.
/// </summary>
public sealed class TicketDeskNewTicketApiTests(ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskNewTicketApiTests> api)
    : IClassFixture<ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskNewTicketApiTests>>, IAsyncLifetime
{
    private const string Staff = "staff@example.com";
    private const string Regular = "user@example.com";
    private const string TitlePrefix = "P011 ";

    /// <summary>A number the page's check takes and no decimal holds.</summary>
    private static readonly string s_tooLarge = new('9', 30);

    private WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program>? _host;

    private WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program> Host => _host!;

    public async Task InitializeAsync()
    {
        _host = api.WithWebHostBuilder(builder => builder.UseSetting("TicketDesk:DemoModeEnabled", "true"));
        _ = _host.Server; // The start seeds the demo data: the tickets, the projects and the demo users.
        await CleanUpAsync();
    }

    public async Task DisposeAsync()
    {
        await CleanUpAsync();
        if (_host is not null)
        {
            await _host.DisposeAsync();
        }
    }

    /// <summary>A help desk user gets every list, the owners (the user chosen) and the help desk to assign, and the demo mode.</summary>
    [Fact]
    [Trait("Item", "P-011")]
    public async Task A_help_desk_user_gets_every_list_owner_and_assignee()
    {
        using var client = await SignedInClientAsync(Staff);

        var form = await GetFormAsync(client);

        (form.IsHtml, form.IsMultiProject, form.ProjectId, form.DemoMode, form.AllowEditTags).ShouldBe((true, true, 0, true, true));
        form.Projects.Select(project => project.ProjectName).ShouldBe(["Default", "NullSoft"]);
        form.TicketTypes.ShouldBe(["Problem", "Question", "Request"]);
        form.Categories.ShouldBe(["Software", "Hardware", "Network"]);
        form.Priorities.ShouldBe(["High", "Medium", "Low"]);
        form.Owners!.Select(owner => (owner.Id, owner.DisplayName)).ShouldBe(
            [(DemoData.AdminUser, "Admin User"), (DemoData.StaffUser, "HelpDesk User"), (DemoData.RegularUser, "Regular User")]);
        form.Owner.ShouldBe(DemoData.StaffUser);
        form.AssignedUsers!.Select(user => (user.Id, user.DisplayName)).ShouldBe([(DemoData.AdminUser, "Admin User"), (DemoData.StaffUser, "HelpDesk User")]);
    }

    /// <summary>
    /// An internal user gets no priority, owner or assignee under the default permissions, and the project selected in the project menu;
    /// the permissions of the settings and the Markdown editor change the form.
    /// </summary>
    [Fact]
    [Trait("Item", "P-011")]
    public async Task An_internal_user_gets_what_the_permissions_allow_and_the_selected_project()
    {
        var nullSoft = await ScalarAsync("SELECT CONVERT(nvarchar(10), ProjectId) FROM dbo.Projects WHERE ProjectName = N'NullSoft';");
        await SeedDatabase.ExecuteAsync(api, $"INSERT INTO dbo.UserSettings (UserId, ListSettingsJson, SelectedProjectId) VALUES (N'{DemoData.RegularUser}', NULL, {nullSoft});");
        using var client = await SignedInClientAsync(Regular);

        var form = await GetFormAsync(client);

        form.ProjectId.ShouldBe(int.Parse(nullSoft, System.Globalization.CultureInfo.InvariantCulture));
        (form.Priorities, form.Owners, form.AssignedUsers, form.AllowEditTags).ShouldBe(((string[]?)null, (UserOptionDto[]?)null, (UserOptionDto[]?)null, true));
        form.Owner.ShouldBe(DemoData.RegularUser);

        await SeedDatabase.ExecuteAsync(api, """
            UPDATE dbo.ApplicationSettings SET
                PermissionsSettingsJson = N'{"AllowInternalUsersToEditPriority":true,"AllowInternalUsersToEditTags":false,"AllowInternalUsersToSetAssigned":true,"AllowInternalUsersToSetOwner":true}',
                ClientSettingsJson = N'{"Settings":{"DefaultTextEditorType":"markdown"}}';
            """);

        var allowed = await GetFormAsync(client);

        (allowed.IsHtml, allowed.AllowEditTags, allowed.Priorities!.Length, allowed.Owners!.Length, allowed.AssignedUsers!.Length).ShouldBe((false, false, 3, 3, 2));
    }

    /// <summary>With one project the form shows none and takes that one.</summary>
    [Fact]
    [Trait("Item", "P-011")]
    public async Task With_one_project_the_form_takes_it()
    {
        await SeedDatabase.ExecuteAsync(api, "DELETE FROM dbo.Projects WHERE ProjectName = N'NullSoft' AND NOT EXISTS (SELECT 1 FROM dbo.Tickets t WHERE t.ProjectId = dbo.Projects.ProjectId);");
        try
        {
            using var client = await SignedInClientAsync(Staff);

            var form = await GetFormAsync(client);

            form.IsMultiProject.ShouldBeFalse();
            form.ProjectId.ShouldBe(int.Parse(await ScalarAsync("SELECT CONVERT(nvarchar(10), ProjectId) FROM dbo.Projects WHERE ProjectName = N'Default';"), System.Globalization.CultureInfo.InvariantCulture));
        }
        finally
        {
            await SeedDatabase.ExecuteAsync(api, "IF NOT EXISTS (SELECT 1 FROM dbo.Projects WHERE ProjectName = N'NullSoft') INSERT INTO dbo.Projects (ProjectName, ProjectDescription) VALUES (N'NullSoft', N'NullSoft Rocks');");
        }
    }

    /// <summary>
    /// A help desk user creates a ticket for another user, assigned: saved as the original saves it, with its tags, its event on behalf of
    /// the owner and both users subscribed; the dates and the durations read in the request's culture, a date that is none left empty.
    /// </summary>
    [Fact]
    [Trait("Item", "P-011")]
    public async Task A_ticket_is_created_on_behalf_of_another_user()
    {
        using var client = await SignedInClientAsync(Staff);
        var project = await ScalarAsync("SELECT CONVERT(nvarchar(10), ProjectId) FROM dbo.Projects WHERE ProjectName = N'Default';");

        using var response = await client.PostAsJsonAsync("/api/ticket/new", Ticket($"{TitlePrefix}Printer on fire") with
        {
            ProjectId = int.Parse(project, System.Globalization.CultureInfo.InvariantCulture),
            Priority = "High",
            AffectsCustomer = true,
            DueDate = "12/24/2026",
            TargetDate = "not a date",
            EstimatedDuration = "2.5",
            ActualDuration = "1000",
            TagList = "printer,fire",
            Owner = DemoData.RegularUser,
            AssignedTo = DemoData.AdminUser,
        });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var id = (await response.Content.ReadFromJsonAsync<CreatedTicketDto>())!.TicketId;
        (await SeedDatabase.LinesAsync(api, $"""
            SELECT CONCAT_WS(N'|', ProjectId, Title, TicketType, Category, Priority, CONVERT(int, AffectsCustomer), CONVERT(nvarchar(10), DueDate, 101),
                ISNULL(CONVERT(nvarchar(10), TargetDate, 101), N'-'), EstimatedDuration, ActualDuration, TagList, Details, CONVERT(int, IsHtml),
                CreatedBy, Owner, AssignedTo, TicketStatus, CurrentStatusSetBy, LastUpdateBy,
                CASE WHEN CreatedDate = CONVERT(datetimeoffset, N'{api.Clock.Now:yyyy-MM-dd HH:mm:ss zzz}') AND CreatedDate = CurrentStatusDate AND CreatedDate = LastUpdateDate THEN N'now' ELSE N'other' END)
            FROM dbo.Tickets WHERE TicketId = {id};
            """)).ShouldBe([$"{project}|{TitlePrefix}Printer on fire|Problem|Hardware|High|1|12/24/2026|-|2.50|1000.00|printer,fire|It smokes|1|{DemoData.StaffUser}|{DemoData.RegularUser}|{DemoData.AdminUser}|0|{DemoData.StaffUser}|{DemoData.StaffUser}|now"]);
        (await SeedDatabase.LinesAsync(api, $"SELECT TagName FROM dbo.TicketTags WHERE TicketId = {id} ORDER BY TicketTagId;")).ShouldBe(["printer", "fire"]);
        (await SeedDatabase.LinesAsync(api, $"SELECT SubscriberId FROM dbo.TicketSubscribers WHERE TicketId = {id} ORDER BY SubscriberId;"))
            .ShouldBe([DemoData.RegularUser, DemoData.AdminUser]);
        (await SeedDatabase.LinesAsync(api, $"SELECT CONCAT_WS(N'|', ForActivity, EventBy, EventDescription, CONVERT(int, IsHtml), ISNULL(Comment, N'-')) FROM dbo.TicketEvents WHERE TicketId = {id};"))
            .ShouldBe([$"65536|{DemoData.StaffUser}|created the ticket on behalf of Regular User|0|-"]);
    }

    /// <summary>An internal user's ticket is their own: the create event and the user its one subscriber; nothing chosen is none.</summary>
    [Fact]
    [Trait("Item", "P-011")]
    public async Task A_ticket_of_the_users_own_is_created()
    {
        using var client = await SignedInClientAsync(Regular);

        using var response = await client.PostAsJsonAsync("/api/ticket/new", Ticket($"{TitlePrefix}Need a mouse") with { IsHtml = false, Details = "Some **bold**", Priority = string.Empty, AssignedTo = string.Empty });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var id = (await response.Content.ReadFromJsonAsync<CreatedTicketDto>())!.TicketId;
        (await SeedDatabase.LinesAsync(api, $"SELECT CONCAT_WS(N'|', Owner, ISNULL(AssignedTo, N'-'), ISNULL(Priority, N'-'), ISNULL(TagList, N'-'), ISNULL(CONVERT(nvarchar(40), DueDate), N'-'), ISNULL(CONVERT(nvarchar(40), EstimatedDuration), N'-'), CONVERT(int, IsHtml), Details) FROM dbo.Tickets WHERE TicketId = {id};"))
            .ShouldBe([$"{DemoData.RegularUser}|-|-|-|-|-|0|Some **bold**"]);
        (await SeedDatabase.LinesAsync(api, $"SELECT SubscriberId FROM dbo.TicketSubscribers WHERE TicketId = {id};")).ShouldBe([DemoData.RegularUser]);
        (await SeedDatabase.LinesAsync(api, $"SELECT CONCAT_WS(N'|', ForActivity, EventDescription) FROM dbo.TicketEvents WHERE TicketId = {id};")).ShouldBe(["32768|created the ticket"]);
    }

    /// <summary>An owner who is no user is named by nothing in the event (written after the code, for the mutation check).</summary>
    [Fact]
    [Trait("Item", "P-011")]
    public async Task An_owner_who_is_no_user_is_named_by_nothing()
    {
        using var client = await SignedInClientAsync(Staff);

        using var response = await client.PostAsJsonAsync("/api/ticket/new", Ticket($"{TitlePrefix}For nobody") with { Owner = "no-such-user" });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var id = (await response.Content.ReadFromJsonAsync<CreatedTicketDto>())!.TicketId;
        (await SeedDatabase.LinesAsync(api, $"SELECT EventDescription FROM dbo.TicketEvents WHERE TicketId = {id};")).ShouldBe(["created the ticket on behalf of {0}"]);
    }

    /// <summary>
    /// A post that is not valid saves nothing and answers 400 with each field's message, as the form shows them: the required fields, the
    /// lengths, the numbers, an HTML text that holds nothing (<c>TicketController.cs:87-94</c>) and a number the culture cannot read.
    /// </summary>
    [Theory]
    [Trait("Item", "P-011")]
    [MemberData(nameof(Refusals))]
    public async Task A_post_that_is_not_valid_is_refused_with_its_messages(string culture, NewTicket ticket, string field, string message)
    {
        using var client = await SignedInClientAsync(Staff, culture);
        var count = await ScalarAsync("SELECT CONVERT(nvarchar(10), COUNT(*)) FROM dbo.Tickets;");

        using var response = await client.PostAsJsonAsync("/api/ticket/new", ticket);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        Errors(await response.Content.ReadAsStringAsync()).ShouldBe([(field, message)]);
        (await ScalarAsync("SELECT CONVERT(nvarchar(10), COUNT(*)) FROM dbo.Tickets;")).ShouldBe(count);
    }

    /// <summary>Every role against both actions (BR-12): the ticket users get the form and create; a pending user is refused both.</summary>
    [Theory]
    [Trait("Item", "P-011")]
    [InlineData(TicketDeskRoles.Administrators, HttpStatusCode.OK)]
    [InlineData(TicketDeskRoles.HelpDeskUsers, HttpStatusCode.OK)]
    [InlineData(TicketDeskRoles.InternalUsers, HttpStatusCode.OK)]
    [InlineData(TicketDeskRoles.PendingUsers, HttpStatusCode.Forbidden)]
    public async Task Each_role_gets_the_form_and_creates_as_its_role_allows(string role, HttpStatusCode expected)
    {
        var userName = $"p011-api-{role.ToLowerInvariant()}@example.com";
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

        using var get = await client.GetAsync("/api/ticket/new");
        using var post = await client.PostAsJsonAsync("/api/ticket/new", Ticket($"{TitlePrefix}{role}"));

        get.StatusCode.ShouldBe(expected);
        post.StatusCode.ShouldBe(expected);
        (await ScalarAsync($"SELECT CONVERT(nvarchar(10), COUNT(*)) FROM dbo.Tickets WHERE Title = N'{TitlePrefix}{role}';")).ShouldBe(expected == HttpStatusCode.OK ? "1" : "0");
    }

    public static TheoryData<string, NewTicket, string, string> Refusals => new()
    {
        { "en-US", Ticket("x") with { ProjectId = null }, "ProjectId", "The Project field is required." },
        { "en-US", Ticket("x") with { Title = " " }, "Title", "The Title field is required." },
        { "en-US", Ticket("x") with { TicketType = null }, "TicketType", "The Type field is required." },
        { "en-US", Ticket("x") with { Category = string.Empty }, "Category", "The Category field is required." },
        { "en-US", Ticket("x") with { Details = null }, "Details", "This field is required." },
        { "en-US", Ticket(new string('x', 501)), "Title", "The field Title must be a string with a maximum length of 500." },
        { "en-US", Ticket("x") with { EstimatedDuration = "abc" }, "EstimatedDuration", "The field Estimated Duration must be a number." },
        { "en-US", Ticket("x") with { ActualDuration = "x1" }, "ActualDuration", "The field Actual Duration must be a number." },
        { "en-US", Ticket("x") with { TagList = new string('t', 101) }, "TagList", "The field Tags must be a string with a maximum length of 100." },
        { "en-US", Ticket("x") with { Details = "<p><br></p>" }, "Details", "This field is required." },
        { "pt-BR", Ticket("x") with { EstimatedDuration = "1,000.5" }, "EstimatedDuration", "The field Duração estimada must be a number." },
        { "pt-BR", Ticket("x") with { ActualDuration = "1,000.5" }, "ActualDuration", "The field Duração real must be a number." },
        { "pt-BR", Ticket("x") with { EstimatedDuration = s_tooLarge }, "EstimatedDuration", $"The value '{s_tooLarge}' is not valid for Duração estimada." },
        { "pt-BR", Ticket("x") with { ActualDuration = s_tooLarge }, "ActualDuration", $"The value '{s_tooLarge}' is not valid for Duração real." },
    };

    private static NewTicket Ticket(string title) => new()
    {
        ProjectId = 1,
        Title = title,
        TicketType = "Problem",
        Category = "Hardware",
        Details = "It smokes",
        IsHtml = true,
    };

    private static List<(string Field, string Message)> Errors(string json)
    {
        using var document = JsonDocument.Parse(json);
        return [.. document.RootElement.GetProperty("errors").EnumerateObject()
            .SelectMany(field => field.Value.EnumerateArray().Select(message => (field.Name, message.GetString()!)))];
    }

    private static async Task<NewTicketFormDto> GetFormAsync(HttpClient client)
    {
        using var response = await client.GetAsync("/api/ticket/new");
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<NewTicketFormDto>())!;
    }

    private async Task<string> ScalarAsync(string sql) => (await SeedDatabase.LinesAsync(api, sql)).Single();

    private Task CleanUpAsync() => SeedDatabase.ExecuteAsync(api, $"""
        DELETE n FROM dbo.TicketEventNotifications n JOIN dbo.Tickets t ON t.TicketId = n.TicketId WHERE t.Title LIKE N'{TitlePrefix}%';
        DELETE s FROM dbo.TicketSubscribers s JOIN dbo.Tickets t ON t.TicketId = s.TicketId WHERE t.Title LIKE N'{TitlePrefix}%';
        DELETE e FROM dbo.TicketEvents e JOIN dbo.Tickets t ON t.TicketId = e.TicketId WHERE t.Title LIKE N'{TitlePrefix}%';
        DELETE g FROM dbo.TicketTags g JOIN dbo.Tickets t ON t.TicketId = g.TicketId WHERE t.Title LIKE N'{TitlePrefix}%';
        DELETE FROM dbo.Tickets WHERE Title LIKE N'{TitlePrefix}%';
        DELETE FROM dbo.UserSettings;
        IF OBJECT_ID(N'deskizr.UserSessions', N'U') IS NOT NULL
            DELETE s FROM deskizr.UserSessions s JOIN dbo.IdentityUsers u ON u.Id = s.UserId WHERE u.UserName LIKE N'p011-%';
        DELETE ur FROM dbo.IdentityUserRoles ur JOIN dbo.IdentityUsers u ON u.Id = ur.UserId WHERE u.UserName LIKE N'p011-%';
        DELETE FROM dbo.IdentityUsers WHERE UserName LIKE N'p011-%';
        UPDATE dbo.ApplicationSettings SET
            PermissionsSettingsJson = N'{"{"}"AllowInternalUsersToEditPriority":false,"AllowInternalUsersToEditTags":true,"AllowInternalUsersToSetAssigned":false,"AllowInternalUsersToSetOwner":false{"}"}',
            ClientSettingsJson = N'{"{"}"Settings":{"{}"}{"}"}';
        """);

    private async Task<HttpClient> SignedInClientAsync(string userName, string culture = "en-US")
    {
        using var anonymous = Host.CreateClient();
        using var signIn = await anonymous.PostAsJsonAsync("/api/auth/sign-in", new SignIn { UserNameOrEmail = userName, Password = "123456" });
        signIn.EnsureSuccessStatusCode();
        var client = Host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", (await signIn.Content.ReadFromJsonAsync<SessionDto>())!.Token);
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd(culture);
        return client;
    }
}
