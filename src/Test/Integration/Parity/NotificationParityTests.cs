using Microsoft.Data.SqlClient;
using Microsoft.Playwright;
using Shouldly;

namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// Roadmap item P-014: subscriptions and unread markers. Original: <c>TicketDesk.Domain/TdDomainContext.cs:255-284</c> (each new event
/// gets its notifications at save), <c>TicketDesk.Domain/Model/TicketEvent.cs:99-115</c> (one row per subscriber of the ticket: new and
/// unread for everyone but the user who wrote the event, read for that user), <c>TicketDesk.Domain/Model/TicketEventNotification.cs</c>
/// and <c>TicketController.ChangeTicketSubscription</c> (<c>TicketController.cs:145-169</c>). The rows show in no page of the original; they
/// are read through the same SQL on both. Each test puts the data back as it found it.
/// </summary>
[Collection(ParityGroup.Name)]
public sealed class NotificationParityTests(ParityFixture fixture) : IAsyncLifetime
{
    private const string DemoPassword = "123456";
    private const string Staff = "staff@example.com";
    private const string Admin = "admin@example.com";
    private const string RegularUserId = "17f78f38-fa68-445f-90de-38896140db28";
    private const string AdminUserId = "64165817-9cb5-472f-8bfb-6a35ca54be6a";
    private const string TitlePrefix = "P014 ";

    private ParitySelectors S => fixture.Selectors;

    public Task InitializeAsync() => ExecuteAsync(
        $"""
        IF OBJECT_ID(N'dbo.p014_Tickets', N'U') IS NOT NULL DROP TABLE dbo.p014_Tickets;
        SELECT TicketId, LastUpdateBy, LastUpdateDate INTO dbo.p014_Tickets FROM dbo.Tickets WHERE Title NOT LIKE N'{TitlePrefix}%';
        DELETE FROM dbo.TicketEventNotifications;
        DELETE FROM dbo.TicketSubscribers;
        """);

    public async Task DisposeAsync()
    {
        await fixture.ClosePagesAsync();
        await ExecuteAsync(
            $"""
            DELETE FROM dbo.TicketEventNotifications;
            DELETE FROM dbo.TicketEvents WHERE ForActivity NOT IN (32768, 65536);
            DELETE FROM dbo.TicketSubscribers;
            DELETE g FROM dbo.TicketTags g JOIN dbo.Tickets t ON t.TicketId = g.TicketId WHERE t.Title LIKE N'{TitlePrefix}%';
            DELETE e FROM dbo.TicketEvents e JOIN dbo.Tickets t ON t.TicketId = e.TicketId WHERE t.Title LIKE N'{TitlePrefix}%';
            DELETE FROM dbo.Tickets WHERE Title LIKE N'{TitlePrefix}%';
            UPDATE t SET t.LastUpdateBy = s.LastUpdateBy, t.LastUpdateDate = s.LastUpdateDate
            FROM dbo.Tickets t JOIN dbo.p014_Tickets s ON s.TicketId = t.TicketId;
            DROP TABLE dbo.p014_Tickets;
            """);
    }

    /// <summary>
    /// A comment by the assignee: every subscriber of the ticket gets a row for the event, the owner, the assignee and a user who watches
    /// it; new and unread for the others, read and not new for the user who wrote it (<c>TicketEvent.CreateSubscriberEventNotifications</c>).
    /// </summary>
    [Fact]
    [Trait("Item", "P-014")]
    public async Task An_event_notifies_every_subscriber_and_is_read_for_its_writer()
    {
        var id = await TicketIdAsync("Test Ticket A");
        await ExecuteAsync($"INSERT INTO dbo.TicketSubscribers (TicketId, SubscriberId) SELECT {id}, Id FROM dbo.IdentityUsers WHERE UserName = N'{Staff}';");
        var page = await SignedInPageAsync(Admin);
        await page.GotoAsync($"ticket/{id}");
        await page.Locator($"{S.TicketActivityButtons}[data-ticket-activity='AddComment']").ClickAsync();
        await Assertions.Expect(page.Locator(S.ActivityCommentEditor)).ToBeVisibleAsync();
        await page.Locator(S.ActivityCommentEditor).FillAsync("On my way.");
        await page.Locator(S.ActivitySubmit).ClickAsync();
        await Assertions.Expect(page.Locator(S.TicketEventTitles).First).ToHaveTextAsync("Admin User added comment");

        (await NotificationsAsync(id)).ShouldBe(
            ["1 admin@example.com new 0 read 1", "1 staff@example.com new 1 read 0", "1 user@example.com new 1 read 0"]);
    }

    /// <summary>
    /// A ticket created on behalf of another user and assigned: its create event notifies the owner and the assignee, new and unread for
    /// both; the help desk user who wrote it is no subscriber and gets none.
    /// </summary>
    [Fact]
    [Trait("Item", "P-014")]
    public async Task A_new_ticket_notifies_its_owner_and_its_assignee()
    {
        var page = await SignedInPageAsync(Staff);
        await page.GotoAsync("ticket/new");
        await Assertions.Expect(page.Locator(S.NewTicketHtmlEditor)).ToBeVisibleAsync();
        await fixture.ChooseAsync(page, S.NewTicketProject, "Default");
        await page.Locator(S.NewTicketTitle).FillAsync($"{TitlePrefix}Screen flickers");
        await fixture.ChooseAsync(page, S.NewTicketType, "Problem");
        await fixture.ChooseAsync(page, S.NewTicketCategory, "Hardware");
        await page.Locator(S.NewTicketHtmlEditor).ClickAsync();
        await page.Locator(S.NewTicketHtmlEditor).PressSequentiallyAsync("Since this morning");
        await fixture.ChooseAsync(page, S.NewTicketOwner, "Regular User");
        await fixture.ChooseAsync(page, S.NewTicketAssignedTo, "Admin User");
        await page.Locator(S.NewTicketSubmit).ClickAsync();
        await Assertions.Expect(page.Locator(S.TicketEventTitles)).ToHaveTextAsync(["HelpDesk User created the ticket on behalf of Regular User"]);

        var id = await TicketIdAsync($"{TitlePrefix}Screen flickers");
        (await NotificationsAsync(id)).ShouldBe(["1 admin@example.com new 1 read 0", "1 user@example.com new 1 read 0"]);
    }

    /// <summary>
    /// A user who watches a ticket and got a notification from it unwatches it (<c>ChangeTicketSubscription</c>): what the button and the
    /// rows show afterwards.
    /// </summary>
    [Fact]
    [Trait("Item", "P-014")]
    public async Task Unwatching_a_ticket_with_a_notification()
    {
        var id = await TicketIdAsync("Test Ticket A");
        var page = await SignedInPageAsync(Staff);
        await page.GotoAsync($"ticket/{id}");
        await Assertions.Expect(page.Locator(S.TicketWatchButton)).ToHaveTextAsync("Watch");
        await page.Locator(S.TicketWatchButton).ClickAsync();
        await Assertions.Expect(page.Locator(S.TicketWatchButton)).ToHaveTextAsync("Unwatch");

        var admin = await SignedInPageAsync(Admin);
        await admin.GotoAsync($"ticket/{id}");
        await admin.Locator($"{S.TicketActivityButtons}[data-ticket-activity='AddComment']").ClickAsync();
        await Assertions.Expect(admin.Locator(S.ActivityCommentEditor)).ToBeVisibleAsync();
        await admin.Locator(S.ActivityCommentEditor).FillAsync("Ordered a part.");
        await admin.Locator(S.ActivitySubmit).ClickAsync();
        await Assertions.Expect(admin.Locator(S.TicketEventTitles).First).ToHaveTextAsync("Admin User added comment");

        await page.GotoAsync($"ticket/{id}");
        await Assertions.Expect(page.Locator(S.TicketWatchButton)).ToHaveTextAsync("Unwatch");
        await page.Locator(S.TicketWatchButton).ClickAsync();
        await Assertions.Expect(page.Locator(S.TicketWatchButton)).ToHaveTextAsync("Watch");
        await page.GotoAsync($"ticket/{id}");

        await Assertions.Expect(page.Locator(S.TicketWatchButton)).ToHaveTextAsync("Watch");
        (await NotificationsAsync(id)).ShouldBe(["1 admin@example.com new 0 read 1", "1 user@example.com new 1 read 0"]);
    }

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

    private async Task<int> TicketIdAsync(string title)
    {
        int? id = null;
        await Eventually.UntilAsync(
            async () =>
            {
                await using var connection = new SqlConnection(fixture.DatabaseConnectionString);
                await connection.OpenAsync();
                await using var command = connection.CreateCommand();
                command.CommandText = "SELECT TicketId FROM dbo.Tickets WHERE Title = @title;";
                command.Parameters.AddWithValue("@title", title);
                id = await command.ExecuteScalarAsync() as int?;
                return id is not null;
            },
            TimeSpan.FromSeconds(5),
            TimeSpan.FromMilliseconds(250));
        return id ?? throw new InvalidOperationException($"No ticket {title}.");
    }

    /// <summary>The ticket's notifications, by subscriber: the events' count since the demo data, the user, the new and read markers.</summary>
    private async Task<List<string>> NotificationsAsync(int ticketId)
    {
        await using var connection = new SqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT CONCAT(COUNT(*), ' ', u.UserName, ' new ', MAX(CAST(n.IsNew AS int)), ' read ', MAX(CAST(n.IsRead AS int)))
            FROM dbo.TicketEventNotifications n JOIN dbo.IdentityUsers u ON u.Id = n.SubscriberId
            WHERE n.TicketId = @id GROUP BY u.UserName ORDER BY u.UserName;
            """;
        command.Parameters.AddWithValue("@id", ticketId);
        var values = new List<string>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            values.Add(reader.GetString(0));
        }

        return values;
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
