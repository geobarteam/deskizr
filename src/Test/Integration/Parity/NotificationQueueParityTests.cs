using System.Text;
using Microsoft.Data.SqlClient;
using Microsoft.Playwright;
using Shouldly;

namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// Roadmap item P-021: the notification queue. Original: <c>App_Start/Startup.PushNotifications.cs:178-257</c> (after each save, the new
/// event notifications and the new tickets, in the background), <c>TdPushNotificationContext.cs:101-157</c> (per subscriber and
/// destination, an item scheduled after the consolidation delay, or added to the item already scheduled; the subscriber's own event
/// cancelled under anti-noise; the new ticket broadcast to the broadcast destinations),
/// <c>Model/TicketPushNotificationEventInfo.cs</c>, <c>Model/TicketPushNotificationItem.cs</c>, <c>Model/NewTicketPushNotificationInfo.cs</c>.
/// The queue shows in no page; it is read through the same SQL on both. Each test puts the data back as it found it.
/// </summary>
[Collection(NotificationQueueParityGroup.Name)]
public sealed class NotificationQueueParityTests(NotificationQueueParityFixture fixture) : IAsyncLifetime
{
    private const string DemoPassword = "123456";
    private const string Staff = "staff@example.com";
    private const string Admin = "admin@example.com";
    private const string RegularUserId = "17f78f38-fa68-445f-90de-38896140db28";
    private const string AdminUserId = "64165817-9cb5-472f-8bfb-6a35ca54be6a";
    private const string TitlePrefix = "P021 ";

    private ParitySelectors S => fixture.Selectors;

    public Task InitializeAsync() => ExecuteAsync(
        $"""
        IF OBJECT_ID(N'dbo.p021_Tickets', N'U') IS NOT NULL DROP TABLE dbo.p021_Tickets;
        SELECT TicketId, LastUpdateBy, LastUpdateDate INTO dbo.p021_Tickets FROM dbo.Tickets WHERE Title NOT LIKE N'{TitlePrefix}%';
        DELETE FROM notifications.TicketPushNotificationItems;
        DELETE FROM notifications.PushNotificationItems;
        """);

    public async Task DisposeAsync()
    {
        await fixture.ClosePagesAsync();
        await ExecuteAsync(
            $"""
            DELETE FROM notifications.TicketPushNotificationItems;
            DELETE FROM notifications.PushNotificationItems;
            DELETE FROM dbo.TicketEventNotifications;
            DELETE FROM dbo.TicketEvents WHERE ForActivity NOT IN (32768, 65536);
            DELETE s FROM dbo.TicketSubscribers s JOIN dbo.IdentityUsers u ON u.Id = s.SubscriberId WHERE u.UserName = N'{Staff}';
            DELETE g FROM dbo.TicketTags g JOIN dbo.Tickets t ON t.TicketId = g.TicketId WHERE t.Title LIKE N'{TitlePrefix}%';
            DELETE e FROM dbo.TicketEvents e JOIN dbo.Tickets t ON t.TicketId = e.TicketId WHERE t.Title LIKE N'{TitlePrefix}%';
            DELETE s FROM dbo.TicketSubscribers s JOIN dbo.Tickets t ON t.TicketId = s.TicketId WHERE t.Title LIKE N'{TitlePrefix}%';
            DELETE FROM dbo.Tickets WHERE Title LIKE N'{TitlePrefix}%';
            UPDATE t SET t.LastUpdateBy = s.LastUpdateBy, t.LastUpdateDate = s.LastUpdateDate
            FROM dbo.Tickets t JOIN dbo.p021_Tickets s ON s.TicketId = t.TicketId;
            DROP TABLE dbo.p021_Tickets;
            """);
    }

    /// <summary>
    /// A comment by the administrator on a ticket three users watch: the help desk user's destination gets an item scheduled after the
    /// consolidation delay with the event; the regular user, whose notifications are off, a disabled item with no send date; the
    /// administrator, who wrote it, none, since anti-noise cancels a subscriber's own event and a cancelled new item is not added.
    /// </summary>
    [Fact]
    [Trait("Item", "P-021")]
    public async Task A_comment_queues_an_item_per_destination_of_the_other_subscribers()
    {
        var id = await TicketIdAsync("Test Ticket A");
        await WatchAsync(id, Staff);
        await CommentAsync(await SignedInPageAsync(Admin), id, "On my way.");

        await QueueShouldBeAsync(id,
            ["ticket staff@example.com Scheduled events 1 canceled 0 retries 0 after 2", "ticket user@example.com Disabled events 1 canceled 0 retries 0 after none"]);
    }

    /// <summary>
    /// Two events in a row: the second comment joins the help desk user's item already scheduled (one item, two events); the disabled
    /// item is not consolidated, so the regular user gets a second one. Then the help desk user's own comment is cancelled in their item
    /// (still scheduled with the first two) and the administrator, now a reader of someone else's event, gets an item of their own.
    /// </summary>
    [Fact]
    [Trait("Item", "P-021")]
    public async Task Events_consolidate_into_the_scheduled_item_and_a_subscriber_s_own_event_is_cancelled_in_it()
    {
        var id = await TicketIdAsync("Test Ticket A");
        await WatchAsync(id, Staff);
        var admin = await SignedInPageAsync(Admin);
        await CommentAsync(admin, id, "On my way.");
        await QueueShouldBeAsync(id,
            ["ticket staff@example.com Scheduled events 1 canceled 0 retries 0 after 2", "ticket user@example.com Disabled events 1 canceled 0 retries 0 after none"]);
        await CommentAsync(admin, id, "Ordered a part.");
        await QueueShouldBeAsync(id,
        [
            "ticket staff@example.com Scheduled events 2 canceled 0 retries 0 after 2", "ticket user@example.com Disabled events 1 canceled 0 retries 0 after none",
            "ticket user@example.com Disabled events 1 canceled 0 retries 0 after none",
        ]);

        await CommentAsync(await SignedInPageAsync(Staff), id, "The part is here.");

        await QueueShouldBeAsync(id,
        [
            "ticket admin@example.com Scheduled events 1 canceled 0 retries 0 after 2", "ticket staff@example.com Scheduled events 2 canceled 1 retries 0 after 2",
            "ticket user@example.com Disabled events 1 canceled 0 retries 0 after none", "ticket user@example.com Disabled events 1 canceled 0 retries 0 after none",
            "ticket user@example.com Disabled events 1 canceled 0 retries 0 after none",
        ]);
    }

    /// <summary>
    /// A ticket created on behalf of the regular user and assigned to the administrator: the new ticket broadcast queues, for each of
    /// the create event's two notifications, an item to each broadcast destination (the help desk users and the administrators), sent at
    /// once; beside them the assignee's item and the owner's disabled one.
    /// </summary>
    [Fact]
    [Trait("Item", "P-021")]
    public async Task A_new_ticket_is_broadcast_to_the_staff_once_per_notification_of_its_create_event()
    {
        var id = await CreateTicketAsync("Screen flickers");

        await QueueShouldBeAsync(id,
        [
            "new ticket admin@example.com Scheduled events - canceled - retries 0 after 0", "new ticket admin@example.com Scheduled events - canceled - retries 0 after 0",
            "new ticket staff@example.com Scheduled events - canceled - retries 0 after 0", "new ticket staff@example.com Scheduled events - canceled - retries 0 after 0",
            "ticket admin@example.com Scheduled events 1 canceled 0 retries 0 after 2", "ticket user@example.com Disabled events 1 canceled 0 retries 0 after none",
        ]);
    }

    /// <summary>
    /// The queued mail's subject (DEV-14: the original stores a <c>BinaryFormatter</c> serialization of the rendered mail, the port JSON,
    /// so each is read in its own form): the ticket's number and title, marked new in the broadcast (<c>Views/Emails/Ticket.cshtml:18</c>).
    /// </summary>
    [Fact]
    [Trait("Item", "P-021")]
    public async Task The_queued_mail_names_the_ticket_and_marks_the_broadcast_new_DEV_14()
    {
        var id = await CreateTicketAsync("Printer jams");
        await QueueShouldBeAsync(id,
        [
            "new ticket admin@example.com Scheduled events - canceled - retries 0 after 0", "new ticket admin@example.com Scheduled events - canceled - retries 0 after 0",
            "new ticket staff@example.com Scheduled events - canceled - retries 0 after 0", "new ticket staff@example.com Scheduled events - canceled - retries 0 after 0",
            "ticket admin@example.com Scheduled events 1 canceled 0 retries 0 after 2", "ticket user@example.com Disabled events 1 canceled 0 retries 0 after none",
        ]);

        var subject = $"Ticket #{id} : {TitlePrefix}Printer jams";
        (await MessageContentAsync(id, "ticket")).ShouldContain(subject);
        (await MessageContentAsync(id, "new ticket")).ShouldContain($"[New] {subject}");
    }

    private async Task<int> CreateTicketAsync(string title)
    {
        var page = await SignedInPageAsync(Staff);
        await page.GotoAsync("ticket/new");
        await Assertions.Expect(page.Locator(S.NewTicketHtmlEditor)).ToBeVisibleAsync();
        await fixture.ChooseAsync(page, S.NewTicketProject, "Default");
        await page.Locator(S.NewTicketTitle).FillAsync($"{TitlePrefix}{title}");
        await fixture.ChooseAsync(page, S.NewTicketType, "Problem");
        await fixture.ChooseAsync(page, S.NewTicketCategory, "Hardware");
        await page.Locator(S.NewTicketHtmlEditor).ClickAsync();
        await page.Locator(S.NewTicketHtmlEditor).PressSequentiallyAsync("Since this morning");
        await fixture.ChooseAsync(page, S.NewTicketOwner, "Regular User");
        await fixture.ChooseAsync(page, S.NewTicketAssignedTo, "Admin User");
        await page.Locator(S.NewTicketSubmit).ClickAsync();
        await Assertions.Expect(page.Locator(S.TicketEventTitles)).ToHaveTextAsync(["HelpDesk User created the ticket on behalf of Regular User"]);
        return await TicketIdAsync($"{TitlePrefix}{title}");
    }

    private Task WatchAsync(int ticketId, string userName) =>
        ExecuteAsync($"INSERT INTO dbo.TicketSubscribers (TicketId, SubscriberId) SELECT {ticketId}, Id FROM dbo.IdentityUsers WHERE UserName = N'{userName}';");

    private async Task CommentAsync(IPage page, int ticketId, string comment)
    {
        await page.GotoAsync($"ticket/{ticketId}");
        await page.Locator($"{S.TicketActivityButtons}[data-ticket-activity='AddComment']").ClickAsync();
        await Assertions.Expect(page.Locator(S.ActivityCommentEditor)).ToBeVisibleAsync();
        await page.Locator(S.ActivityCommentEditor).FillAsync(comment);
        var events = await page.Locator(S.TicketEventTitles).CountAsync();
        await page.Locator(S.ActivitySubmit).ClickAsync();
        await Assertions.Expect(page.Locator(S.TicketEventTitles)).ToHaveCountAsync(events + 1);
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

    /// <summary>The queue is filled in the background after the save: read until it holds what is expected, or for 20 seconds.</summary>
    private async Task QueueShouldBeAsync(int ticketId, string[] expected)
    {
        var queue = await QueueAsync(ticketId);
        await Eventually.UntilAsync(
            async () =>
            {
                try
                {
                    return (queue = await QueueAsync(ticketId)).SequenceEqual(expected);
                }
                catch (SqlException deadlock) when (deadlock.Number == 1205)
                {
                    return false; // the read was the victim of the application's own write: read again
                }
            },
            TimeSpan.FromSeconds(20),
            TimeSpan.FromMilliseconds(500));
        queue.ShouldBe(expected);
    }

    /// <summary>
    /// The ticket's queued items: the content source, the destination, the status, the count of events and of cancelled events (a dash
    /// for an item without that part), the retries and the minutes from creation to the send date.
    /// </summary>
    private async Task<List<string>> QueueAsync(int ticketId)
    {
        await using var connection = new SqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = QueueSql;
        command.Parameters.AddWithValue("@id", ticketId);
        var values = new List<string>();
        await using (var reader = await command.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                values.Add(reader.GetString(0));
            }
        }

        values.Sort(StringComparer.Ordinal);
        return values;
    }

    /// <summary>The queue's items of the ticket <c>@id</c>, one line each, unordered; in the API test of the queue too.</summary>
    internal const string QueueSql =
            """
            SELECT CONCAT(i.ContentSourceType, ' ', d.DestinationAddress, ' ',
                CHOOSE(i.DeliveryStatus + 1, 'Scheduled', 'Sent', 'Retrying', 'Failed', 'Canceled', 'Disabled', 'NotAvailable'),
                ' events ', CASE WHEN t.PushNotificationItemId IS NULL THEN '-' WHEN ISNULL(t.TicketEventsList, '') = '' THEN '0'
                    ELSE CAST(LEN(t.TicketEventsList) - LEN(REPLACE(t.TicketEventsList, ',', '')) + 1 AS varchar(9)) END,
                ' canceled ', CASE WHEN t.PushNotificationItemId IS NULL THEN '-' WHEN ISNULL(t.CanceledEventsList, '') = '' THEN '0'
                    ELSE CAST(LEN(t.CanceledEventsList) - LEN(REPLACE(t.CanceledEventsList, ',', '')) + 1 AS varchar(9)) END,
                ' retries ', i.RetryCount,
                ' after ', CASE WHEN i.ScheduledSendDate IS NULL THEN 'none'
                    ELSE CAST(CAST(ROUND(DATEDIFF(millisecond, i.CreatedDate, i.ScheduledSendDate) / 60000.0, 0) AS int) AS varchar(9)) END)
            FROM notifications.PushNotificationItems i
            JOIN notifications.PushNotificationDestinations d ON d.DestinationId = i.DestinationId
            LEFT JOIN notifications.TicketPushNotificationItems t ON t.PushNotificationItemId = i.PushNotificationItemId
            WHERE i.ContentSourceId = @id
            """;

    /// <summary>
    /// The message of one of the ticket's items as text: the original's base64 <c>BinaryFormatter</c> bytes decoded, its strings standing
    /// in them as UTF-8; the port's JSON as it is (DEV-14).
    /// </summary>
    private async Task<string> MessageContentAsync(int ticketId, string contentSourceType)
    {
        await using var connection = new SqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT TOP 1 MessageContent FROM notifications.PushNotificationItems WHERE ContentSourceId = @id AND ContentSourceType = @type;";
        command.Parameters.AddWithValue("@id", ticketId);
        command.Parameters.AddWithValue("@type", contentSourceType);
        var content = (string)(await command.ExecuteScalarAsync())!;
        return fixture.Application == ParityApplication.Original ? Encoding.UTF8.GetString(Convert.FromBase64String(content)) : content;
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
