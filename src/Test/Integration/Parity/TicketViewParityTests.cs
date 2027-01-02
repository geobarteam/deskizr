using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.Playwright;
using Shouldly;

namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// Roadmap item P-010: a ticket's page. Original: <c>TicketDesk.Web.Client/Controllers/TicketController.cs:42-60, 118-169</c>,
/// <c>Views/Ticket/Index.cshtml</c> with its partials <c>_TicketDetails</c>, <c>_TicketEvents</c> and <c>_TicketFiles</c>, the activity
/// buttons of <c>TicketActivityController.ActivityButtons</c> (<c>TdDomainSecurityProviderBase.GetValidTicketActivities</c>,
/// <c>Ticket.GetAvailableActivites</c>), and the watch button of <c>Scripts/ticketdesk/edit-ticket.js</c>. The partials become one page
/// fed by the API (DEV-27); Markdown is rendered with Markdig (DEV-11) and sanitized as the original does. The demo data: 37 tickets in
/// Default, each created by an event and tagged test and moretest, no subscriber, no attachment. Each test leaves the data as it found it.
/// </summary>
[Collection(ParityGroup.Name)]
public sealed class TicketViewParityTests(ParityFixture fixture) : IAsyncLifetime
{
    private const string DemoPassword = "123456";
    private const string Staff = "staff@example.com";
    private const string Regular = "user@example.com";
    private const string Admin = "admin@example.com";

    /// <summary>A date and time as the original's US English shows it: <c>ToShortDateString</c> and <c>ToShortTimeString</c>.</summary>
    private static readonly Regex s_dateAndTime = new(@"^\s*\d{1,2}/\d{1,2}/\d{4} \d{1,2}:\d{2} [AP]M\s*$");

    private static readonly Regex s_empty = new(@"^\s*$");

    private ParitySelectors S => fixture.Selectors;

    public Task InitializeAsync() => ExecuteAsync("DELETE FROM dbo.TicketSubscribers;");

    /// <summary>The subscribers and the users the tests added, the same SQL on both, so no later test sees them.</summary>
    public async Task DisposeAsync()
    {
        await fixture.ClosePagesAsync();
        await ExecuteAsync(
            """
            DELETE FROM dbo.TicketSubscribers;
            IF OBJECT_ID(N'notifications.PushNotificationDestinations', N'U') IS NOT NULL
            BEGIN
                DELETE d FROM notifications.PushNotificationDestinations d JOIN dbo.IdentityUsers u ON u.Id = d.SubscriberId WHERE u.UserName LIKE N'p010-%';
                DELETE s FROM notifications.SubscriberPushNotificationSettings s JOIN dbo.IdentityUsers u ON u.Id = s.SubscriberId WHERE u.UserName LIKE N'p010-%';
            END;
            IF OBJECT_ID(N'deskizr.UserSessions', N'U') IS NOT NULL
                DELETE s FROM deskizr.UserSessions s JOIN dbo.IdentityUsers u ON u.Id = s.UserId WHERE u.UserName LIKE N'p010-%';
            DELETE s FROM dbo.UserSettings s JOIN dbo.IdentityUsers u ON u.Id = s.UserId WHERE u.UserName LIKE N'p010-%';
            DELETE ur FROM dbo.IdentityUserRoles ur JOIN dbo.IdentityUsers u ON u.Id = ur.UserId WHERE u.UserName LIKE N'p010-%';
            DELETE FROM dbo.IdentityUsers WHERE UserName LIKE N'p010-%';
            """);
    }

    [Fact]
    [Trait("Item", "P-010")]
    public async Task The_ticket_shows_its_details_its_activity_buttons_its_history_and_the_way_back()
    {
        var id = await TicketIdAsync("Test Ticket A");
        var page = await SignedInPageAsync(Staff);

        await page.GotoAsync($"ticket/{id}");

        await Assertions.Expect(page.Locator(S.TicketHeader)).ToHaveTextAsync(["Active", $"#{id}", "Test Ticket A"]);
        await Assertions.Expect(page.Locator(S.TicketProject)).ToHaveTextAsync("Default");
        await Assertions.Expect(page.Locator(S.TicketTags)).ToHaveTextAsync(["test", "moretest"]);
        await Assertions.Expect(page.Locator(S.TicketSummary)).ToHaveTextAsync(["Low Priority Software Problem", "Assigned To: Admin User", "Owned By: Regular User"]);
        await Assertions.Expect(page.Locator(S.TicketDetailsText)).ToHaveTextAsync(new Regex(@"^\s*Lorem ipsum dolor sit amet, .* pretium tellus\.\s*$"));
        await Assertions.Expect(page.Locator(S.TicketSidebarLabels)).ToHaveTextAsync(
            ["Status", "Due Date", "Target Date", "Resolution Date", "Updated By", "Updated Date", "Status By", "Status Date", "Created By", "Created Date", "Estimated Duration", "Actual Duration", "Subscribers"]);
        await Assertions.Expect(page.Locator(S.TicketSidebarValues)).ToHaveTextAsync(
            [Exactly("Active"), s_empty, s_empty, s_empty, Exactly("HelpDesk User"), s_dateAndTime, Exactly("HelpDesk User"), s_dateAndTime, Exactly("Regular User"), s_dateAndTime, s_empty, s_empty, s_empty]);
        await Assertions.Expect(page.Locator(S.TicketWatchButton)).ToHaveTextAsync("Watch");
        await Assertions.Expect(page.Locator(S.TicketWatchButton)).ToHaveAttributeAsync(S.TicketWatchTitleAttribute, "Watch Ticket");
        await Assertions.Expect(page.Locator(S.TicketActivityButtons)).ToHaveTextAsync(["Comment", "Take Over", "Re-assign", "Edit Attachments"]);
        await Assertions.Expect(page.Locator(S.TicketFilesHeading)).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator(S.TicketEventsHeading)).ToHaveTextAsync("Activity");
        await Assertions.Expect(page.Locator(S.TicketEventTitles)).ToHaveTextAsync(["Regular User created the ticket"]);
        await Assertions.Expect(page.Locator(S.TicketEventDates)).ToHaveTextAsync([new Regex(@"^\s*\w+, \w+ \d{1,2}, \d{4}\s+\d{1,2}:\d{2} [AP]M\s*$")]);
        await Assertions.Expect(page.Locator(S.TicketEventComments)).ToHaveCountAsync(0);

        await page.Locator(S.TicketBackLink).ClickAsync();

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "tickets").ToString());
    }

    /// <summary>DEV-58: on a phone the original hides the panel with the dates and the subscribers, Deskizr shows it below the details.</summary>
    [Fact]
    [Trait("Item", "P-010")]
    [Trait("AC", "AC-14")]
    public async Task DEV58_the_panel_with_the_dates_on_a_phone()
    {
        var id = await TicketIdAsync("Test Ticket A");
        var page = await SignedInPageAsync(Staff);

        await page.SetViewportSizeAsync(390, 900);
        await page.GotoAsync($"ticket/{id}");

        await Assertions.Expect(page.Locator(S.TicketDetailsText)).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator(S.TicketSidebarLabels).Filter(new() { Visible = true }))
            .ToHaveCountAsync(fixture.Application == ParityApplication.Port ? 13 : 0);
    }

    /// <summary>
    /// The activity buttons are the activities the ticket's state allows the user, within what the user's role permits, in the order of
    /// their flags; an administrator may also act as the ticket's owner (<c>TdDomainSecurityProviderBase.cs:63-114</c>, <c>Ticket.cs:311-393</c>).
    /// </summary>
    [Theory]
    [Trait("Item", "P-010")]
    [InlineData(Regular, "Test Unassigned Ticket", new[] { "Comment", "Force Close", "Edit Attachments", "Edit" })]
    [InlineData(Admin, "Test Ticket B", new[] { "Comment", "Request More Info", "Resolve", "Pass", "Give Up", "Force Close", "Edit Attachments", "Edit" })]
    [InlineData(Staff, "Test Unassigned Ticket", new[] { "Comment", "Take Over", "Assign", "Edit Attachments" })]
    [InlineData(Admin, "Test Ticket L", new[] { "Re-open" })]
    [InlineData(Regular, "Test Ticket L", new[] { "Re-open" })]
    public async Task The_activity_buttons_are_the_ones_the_ticket_and_the_role_allow(string userName, string title, string[] buttons)
    {
        var id = await TicketIdAsync(title);
        var page = await SignedInPageAsync(userName);

        await page.GotoAsync($"ticket/{id}");

        await Assertions.Expect(page.Locator(S.TicketHeader).Nth(2)).ToHaveTextAsync(title);
        await Assertions.Expect(page.Locator(S.TicketActivityButtons)).ToHaveTextAsync(buttons);
    }

    [Fact]
    [Trait("Item", "P-010")]
    public async Task Watch_subscribes_the_user_to_the_ticket_and_unwatch_ends_it()
    {
        var id = await TicketIdAsync("Test Ticket A");
        var page = await SignedInPageAsync(Staff);
        await page.GotoAsync($"ticket/{id}");
        await Assertions.Expect(page.Locator(S.TicketWatchButton)).ToHaveTextAsync("Watch");

        await page.Locator(S.TicketWatchButton).ClickAsync();

        await Assertions.Expect(page.Locator(S.TicketWatchButton)).ToHaveTextAsync("Unwatch");
        await Assertions.Expect(page.Locator(S.TicketWatchButton)).ToHaveAttributeAsync(S.TicketWatchTitleAttribute, "Unwatch Ticket");
        await Assertions.Expect(page.Locator(S.TicketSidebarValues).Last).ToHaveTextAsync("HelpDesk User");
        (await SubscribersAsync(id)).ShouldBe(["staff@example.com"]);

        await page.ReloadAsync();
        await Assertions.Expect(page.Locator(S.TicketWatchButton)).ToHaveTextAsync("Unwatch");

        await page.Locator(S.TicketWatchButton).ClickAsync();

        await Assertions.Expect(page.Locator(S.TicketWatchButton)).ToHaveTextAsync("Watch");
        await Assertions.Expect(page.Locator(S.TicketSidebarValues).Last).ToHaveTextAsync(s_empty);
        (await SubscribersAsync(id)).ShouldBeEmpty();
    }

    /// <summary>
    /// Markdown details are rendered with automatic links and a line break for each new line, and every text is sanitized before it is
    /// shown: a script, an event handler attribute (<c>TicketExtensions.HtmlDetails</c>, <c>TicketEventExtensions.HtmlComment</c>, DEV-11).
    /// A comment stored as HTML is shown as HTML. The newest event comes first.
    /// </summary>
    [Fact]
    [Trait("Item", "P-010")]
    public async Task Markdown_is_rendered_and_html_is_sanitized_in_the_details_and_the_comments()
    {
        var id = await TicketIdAsync("Test Ticket C");
        await ExecuteAsync($"""
            UPDATE dbo.Tickets SET Details = N'Some **bold** text' + NCHAR(10) + N'next line <script>window.injected = 1;</script> see http://example.com/page' WHERE TicketId = {id};
            INSERT INTO dbo.TicketEvents (TicketId, EventDescription, Comment, IsHtml, EventBy, EventDate, ForActivity)
            SELECT {id}, N'commented', N'<p>Hi <b>there</b></p><script>window.injected = 2;</script><img src="x.png" onerror="window.injected = 3">', 1, Id, DATEADD(minute, 5, SYSDATETIMEOFFSET()), 1
            FROM dbo.IdentityUsers WHERE UserName = N'{Staff}';
            """);
        try
        {
            var page = await SignedInPageAsync(Staff);

            await page.GotoAsync($"ticket/{id}");

            await Assertions.Expect(page.Locator($"{S.TicketDetailsText} strong")).ToHaveTextAsync("bold");
            await Assertions.Expect(page.Locator($"{S.TicketDetailsText} br")).ToHaveCountAsync(1);
            await Assertions.Expect(page.Locator($"{S.TicketDetailsText} a")).ToHaveAttributeAsync("href", "http://example.com/page");
            await Assertions.Expect(page.Locator($"{S.TicketDetailsText} script")).ToHaveCountAsync(0);
            await Assertions.Expect(page.Locator(S.TicketEventTitles)).ToHaveTextAsync(["HelpDesk User commented", "Regular User created the ticket"]);
            await Assertions.Expect(page.Locator(S.TicketEventComments)).ToHaveCountAsync(1);
            await Assertions.Expect(page.Locator($"{S.TicketEventComments} b")).ToHaveTextAsync("there");
            await Assertions.Expect(page.Locator($"{S.TicketEventComments} img")).ToHaveCountAsync(1);
            await Assertions.Expect(page.Locator($"{S.TicketEventComments} img[onerror]")).ToHaveCountAsync(0);
            await Assertions.Expect(page.Locator($"{S.TicketEventComments} script")).ToHaveCountAsync(0);
            (await page.EvaluateAsync<int?>("() => window.injected ?? null")).ShouldBeNull();
        }
        finally
        {
            await ExecuteAsync($"""
                DELETE FROM dbo.TicketEvents WHERE TicketId = {id} AND EventDescription = N'commented';
                UPDATE dbo.Tickets SET Details = (SELECT TOP 1 Details FROM dbo.Tickets WHERE Title = N'Test Ticket A') WHERE TicketId = {id};
                """);
        }
    }

    [Fact]
    [Trait("Item", "P-010")]
    public async Task The_files_attached_to_the_ticket_are_listed()
    {
        var id = await TicketIdAsync("Test Ticket D");
        var folder = fixture.AttachmentFolder(id);
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, "notes.txt"), "Some notes.");
        try
        {
            var page = await SignedInPageAsync(Staff);

            await page.GotoAsync($"ticket/{id}");

            await Assertions.Expect(page.Locator(S.TicketFilesHeading)).ToHaveTextAsync("Files:");
            await Assertions.Expect(page.Locator(S.TicketFileLinks)).ToHaveTextAsync(["notes.txt"]);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>
    /// The ticket page is for the ticket users, whatever ticket it shows (<c>TicketController</c>'s <c>TdAuthorize</c>): an internal user
    /// opens a ticket of another user, a pending user goes to access denied.
    /// </summary>
    [Theory]
    [Trait("Item", "P-010")]
    [InlineData("TdInternalUsers", true)]
    [InlineData("TdPendingUsers", false)]
    public async Task A_ticket_user_opens_any_ticket_and_a_pending_user_none(string role, bool allowed)
    {
        var id = await TicketIdAsync("Test Ticket B");
        var userName = $"p010-{role.ToLowerInvariant()}@example.com";
        await AddUserAsync(userName, role);
        var page = await SignedInPageAsync(userName);

        await page.GotoAsync($"ticket/{id}");

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, allowed ? $"ticket/{id}" : "access-denied").ToString());
        await Assertions.Expect(page.Locator(S.TicketHeader)).ToHaveCountAsync(allowed ? 3 : 0);
        await Assertions.Expect(page.Locator(S.TicketActivityButtons)).ToHaveCountAsync(allowed ? 2 : 0);
    }

    [Theory]
    [Trait("Item", "P-010")]
    [InlineData("ticket/999999")]
    [InlineData("ticket")]
    public async Task A_ticket_that_does_not_exist_or_no_ticket_goes_to_the_ticket_center(string route)
    {
        var page = await SignedInPageAsync(Staff);

        await page.GotoAsync(route);

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "tickets").ToString());
        await Assertions.Expect(page.Locator(S.TicketListActiveMenuLink)).ToHaveTextAsync("Unassigned");
    }

    /// <summary>This text alone, whatever white space the markup puts around it.</summary>
    private static Regex Exactly(string text) => new($@"^\s*{Regex.Escape(text)}\s*$");

    private async Task<int> TicketIdAsync(string title) =>
        (int)(await ScalarAsync("SELECT TicketId FROM dbo.Tickets WHERE Title = @value;", title))!;

    private async Task<List<string>> SubscribersAsync(int ticketId)
    {
        await using var connection = new SqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT u.UserName FROM dbo.TicketSubscribers s JOIN dbo.IdentityUsers u ON u.Id = s.SubscriberId WHERE s.TicketId = @id ORDER BY u.UserName;";
        command.Parameters.AddWithValue("@id", ticketId);
        var names = new List<string>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            names.Add(reader.GetString(0));
        }

        return names;
    }

    /// <summary>A user copied from the regular demo user (its password and security stamp) in one role, once, by the same SQL on both.</summary>
    private Task<object?> AddUserAsync(string userName, string role) =>
        ScalarAsync(
            """
            IF NOT EXISTS (SELECT 1 FROM dbo.IdentityUsers WHERE UserName = @value)
            BEGIN
                DECLARE @id nvarchar(128) = CONVERT(nvarchar(128), NEWID());
                INSERT INTO dbo.IdentityUsers (Id, DisplayName, Email, EmailConfirmed, PasswordHash, SecurityStamp, PhoneNumber, PhoneNumberConfirmed,
                    TwoFactorEnabled, LockoutEndDateUtc, LockoutEnabled, AccessFailedCount, UserName)
                SELECT @id, N'Role User', @value, 0, PasswordHash, SecurityStamp, NULL, 0, 0, NULL, 1, 0, @value
                FROM dbo.IdentityUsers WHERE UserName = N'user@example.com';
                INSERT INTO dbo.IdentityUserRoles (UserId, RoleId) SELECT @id, Id FROM dbo.IdentityRoles WHERE Name = @role;
            END
            SELECT 0;
            """,
            userName,
            role);

    /// <summary>A page signed in as <paramref name="userName"/> (password 123456), waited for until the account menu shows.</summary>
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

    private async Task<object?> ScalarAsync(string sql, string value, string? role = null)
    {
        await using var connection = new SqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddWithValue("@value", value);
        if (role is not null)
        {
            command.Parameters.AddWithValue("@role", role);
        }

        return await command.ExecuteScalarAsync();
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
