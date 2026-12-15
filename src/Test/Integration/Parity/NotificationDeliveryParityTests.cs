using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.Playwright;
using MimeKit;
using Shouldly;

namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// Both applications out of demo mode with e-mail notifications on and the SMTP delivery provider enabled, pointed at the local SMTP sink
/// (reference run Q-5) on port 2526, the same SQL on both before the start (roadmap item P-022). The delivery interval is one minute and
/// consolidation is off, so that an item is due at once and sent at the next round of the scheduler; the demo users get the
/// destinations of <see cref="NotificationQueueParityFixture"/>.
/// </summary>
public sealed class NotificationDeliveryParityFixture : ParityFixture
{
    /// <summary>The sink's port.</summary>
    public const int SinkPort = 2526;

    /// <summary>The settings with the SMTP provider on the sink, the same SQL on both, and in the API test of the delivery.</summary>
    public static readonly string DeliverySettingsSql = NotificationQueueParityFixture.NotificationSettingsSql.Replace(
        """{"DeliveryProviderSettings":[],"IsEnabled":true,"IsBackgroundQueueEnabled":true,"DeliveryIntervalMinutes":600,"RetryAttempts":5,"RetryIntervalMinutes":2,"AntiNoiseSettings":{"IsConsolidationEnabled":true""",
        """{"DeliveryProviderSettings":[{"ProviderAssemblyQualifiedName":"TicketDesk.PushNotifications.Delivery.SmtpDeliveryProvider, TicketDesk.PushNotifications","IsEnabled":true,"ProviderConfigurationData":{"SmtpServer":"localhost","SmtpPort":2526,"EnableSsl":false,"SmtpUserName":null,"SmtpPassword":null,"SmtpFromAddress":"helpdesk@example.com","SmtpFromDisplayName":"TicketDesk"}}],"IsEnabled":true,"IsBackgroundQueueEnabled":true,"DeliveryIntervalMinutes":1,"RetryAttempts":5,"RetryIntervalMinutes":2,"AntiNoiseSettings":{"IsConsolidationEnabled":false""",
        StringComparison.Ordinal);

    public SmtpSink Sink { get; } = new(SinkPort);

    protected override bool DemoMode => false;

    protected override string BeforeStartSql => DeliverySettingsSql;
}

/// <summary>The delivery's parity tests share one fixture and run alone, as the other groups that start their own application.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class NotificationDeliveryParityGroup : ICollectionFixture<NotificationDeliveryParityFixture>
{
    public const string Name = "Parity with mail delivery";
}

/// <summary>
/// Roadmap item P-022: the ticket e-mail rendered and delivered. Original: <c>InProcessPushNotificationScheduler.cs</c> (at start and then
/// every delivery interval, every ready item sent one after the other), <c>PushNotificationDeliveryManager.cs:99-140</c> (the next item due,
/// its destination's provider), <c>Delivery/Base/PushNotificationDeliveryProviderBase.cs</c> (sent: no send date left),
/// <c>Delivery/SmtpDeliveryProvider.cs</c> (to the destination with its name, from the configured sender), <c>Views/Emails/</c> (the
/// subject, the text and the HTML bodies, DEV-16). The mail is read from the sink, the queue through the same SQL on both.
/// </summary>
[Collection(NotificationDeliveryParityGroup.Name)]
public sealed class NotificationDeliveryParityTests(NotificationDeliveryParityFixture fixture) : IAsyncLifetime
{
    private const string DemoPassword = "123456";
    private const string Staff = "staff@example.com";
    private const string RegularUserId = "17f78f38-fa68-445f-90de-38896140db28";
    private const string AdminUserId = "64165817-9cb5-472f-8bfb-6a35ca54be6a";
    private const string TitlePrefix = "P022 ";

    private ParitySelectors S => fixture.Selectors;

    public Task InitializeAsync()
    {
        fixture.Sink.Messages.Clear();
        return ExecuteAsync(
            $"""
            IF OBJECT_ID(N'dbo.p022_Tickets', N'U') IS NOT NULL DROP TABLE dbo.p022_Tickets;
            SELECT TicketId, LastUpdateBy, LastUpdateDate INTO dbo.p022_Tickets FROM dbo.Tickets WHERE Title NOT LIKE N'{TitlePrefix}%';
            DELETE FROM notifications.TicketPushNotificationItems;
            DELETE FROM notifications.PushNotificationItems;
            """);
    }

    public Task DisposeAsync() => ExecuteAsync(
        $"""
        DELETE FROM notifications.TicketPushNotificationItems;
        DELETE FROM notifications.PushNotificationItems;
        DELETE FROM dbo.TicketEventNotifications;
        DELETE FROM dbo.TicketEvents WHERE ForActivity NOT IN (32768, 65536);
        DELETE g FROM dbo.TicketTags g JOIN dbo.Tickets t ON t.TicketId = g.TicketId WHERE t.Title LIKE N'{TitlePrefix}%';
        DELETE e FROM dbo.TicketEvents e JOIN dbo.Tickets t ON t.TicketId = e.TicketId WHERE t.Title LIKE N'{TitlePrefix}%';
        DELETE s FROM dbo.TicketSubscribers s JOIN dbo.Tickets t ON t.TicketId = s.TicketId WHERE t.Title LIKE N'{TitlePrefix}%';
        DELETE FROM dbo.Tickets WHERE Title LIKE N'{TitlePrefix}%';
        UPDATE t SET t.LastUpdateBy = s.LastUpdateBy, t.LastUpdateDate = s.LastUpdateDate
        FROM dbo.Tickets t JOIN dbo.p022_Tickets s ON s.TicketId = t.TicketId;
        DROP TABLE dbo.p022_Tickets;
        """);

    /// <summary>
    /// A ticket created by the help desk user on behalf of the regular user and assigned to the administrator: at the scheduler's next
    /// round the new ticket broadcast (twice to each of the staff, once per notification of the create event) and the assignee's mail
    /// are sent through SMTP, each to the destination with its name, from the configured sender; each sent item keeps no send date;
    /// the regular user's disabled item is not sent.
    /// </summary>
    [Fact]
    [Trait("Item", "P-022")]
    public async Task A_new_ticket_s_mail_is_sent_through_smtp_to_each_due_destination()
    {
        var id = await CreateTicketAsync("Screen flickers");
        var subject = $"Ticket #{id} : {TitlePrefix}Screen flickers";

        var mails = await MailsAsync(5);

        mails.Select(Summary).Order(StringComparer.Ordinal).ShouldBe(
        [
            $"\"Admin User\" <admin@example.com> from \"TicketDesk\" <helpdesk@example.com>: {subject}",
            $"\"Admin User\" <admin@example.com> from \"TicketDesk\" <helpdesk@example.com>: [New] {subject}",
            $"\"Admin User\" <admin@example.com> from \"TicketDesk\" <helpdesk@example.com>: [New] {subject}",
            $"\"HelpDesk User\" <staff@example.com> from \"TicketDesk\" <helpdesk@example.com>: [New] {subject}",
            $"\"HelpDesk User\" <staff@example.com> from \"TicketDesk\" <helpdesk@example.com>: [New] {subject}",
        ]);
        (await QueueAsync(id)).ShouldBe(
        [
            "new ticket admin@example.com Sent retries 0 send none", "new ticket admin@example.com Sent retries 0 send none",
            "new ticket staff@example.com Sent retries 0 send none", "new ticket staff@example.com Sent retries 0 send none",
            "ticket admin@example.com Sent retries 0 send none", "ticket user@example.com Disabled retries 0 send none",
        ]);
    }

    /// <summary>
    /// The mail's text body (<c>Views/Emails/Ticket.Text.cshtml</c>, DEV-16): the ticket's number, its category and type, its title, its
    /// status, its users by their display names, its details and its events; read line by line, the blank lines and the times of day
    /// left out, the dates as the culture writes them.
    /// </summary>
    [Fact]
    [Trait("Item", "P-022")]
    public async Task The_mail_s_text_body_shows_the_ticket_and_its_activity()
    {
        var id = await CreateTicketAsync("Printer jams");

        var mail = (await MailsAsync(5)).Where(found => !(found.Subject ?? string.Empty).StartsWith('[')).ShouldHaveSingleItem();

        // The dates in the server's own culture, as the original writes them in its background work: this machine's, the tests' own.
        var today = DateTime.Now.ToString("D", System.Globalization.CultureInfo.CurrentCulture);
        var shortToday = DateTime.Now.ToString("d", System.Globalization.CultureInfo.CurrentCulture);
        Lines(mail.TextBody ?? string.Empty).ShouldBe(
        [
            "----------------------------------------------------------------",
            $"Ticket #{id} -  Hardware Problem",
            $"{TitlePrefix}Printer jams",
            "----------------------------------------------------------------",
            "Status: Active",
            "Assigned To: Admin User",
            "Owner: Regular User",
            $"Updated by: HelpDesk User at {shortToday} <time>",
            "Details",
            "Since this morning",
            "----------------------------------------------------------------",
            "Activity",
            "----------------------------------------------------------------",
            "HelpDesk User created the ticket on behalf of Regular User",
            $"{today} <time>",
            "----------------------------------------------------------------",
        ]);
    }

    /// <summary>
    /// The mail's HTML body (<c>Views/Emails/Ticket.Html.cshtml</c>, DEV-16): the ticket's status, number and title, each a link to the
    /// ticket's page, and its users and events; read as the text a reader sees, its links' targets beside it.
    /// </summary>
    [Fact]
    [Trait("Item", "P-022")]
    public async Task The_mail_s_html_body_links_the_ticket_and_shows_its_activity()
    {
        var id = await CreateTicketAsync("Mouse stuck");

        var mail = (await MailsAsync(5)).Where(found => !(found.Subject ?? string.Empty).StartsWith('[')).ShouldHaveSingleItem();

        var today = DateTime.Now.ToString("D", System.Globalization.CultureInfo.CurrentCulture);
        var shortToday = DateTime.Now.ToString("d", System.Globalization.CultureInfo.CurrentCulture);
        var html = mail.HtmlBody ?? string.Empty;
        Regex.Matches(html, "href=\"([^\"]*)\"").Select(match => match.Groups[1].Value).ShouldBe([$"/ticket/{id}", $"/ticket/{id}", $"/ticket/{id}"]);
        Lines(Regex.Replace(html.Contains("<body>", StringComparison.Ordinal) ? html[html.IndexOf("<body>", StringComparison.Ordinal)..] : html, "<[^>]+>", "\n")).ShouldBe(
        [
            "Active",
            $"#{id}",
            $"{TitlePrefix}Mouse stuck",
            "Hardware Problem",
            "Project: Default",
            "Assigned To: Admin User",
            "Owner: Regular User",
            $"Updated by: HelpDesk User at {shortToday} <time>",
            "Since this morning",
            "Activity",
            "HelpDesk User",
            "created the ticket on behalf of Regular User",
            today,
            "<time>",
        ]);
    }

    private static string Summary(MimeMessage mail) => $"{mail.To.Single()} from {mail.From.Single()}: {mail.Subject}";

    /// <summary>
    /// A body's lines, each trimmed, the blank ones left out, each time of day written <c>&lt;time&gt;</c> and each short date
    /// <c>&lt;date&gt;</c>, since the two applications save at different moments.
    /// </summary>
    private static List<string> Lines(string body) =>
    [
        .. body.Split('\n')
            .Select(line => System.Net.WebUtility.HtmlDecode(line).Trim())
            .Where(line => line.Length > 0)
            .Select(line => Regex.Replace(line, @"\b\d{1,2}:\d{2}( [AP]M)?", "<time>"))
            .Select(line => Regex.Replace(line, @"\b\d{1,2}/\d{1,2}/\d{4}\b", "<date>")),
    ];

    /// <summary>The mail sent at the scheduler's next round, which comes within a minute: waited for until the count is there, or for 150 seconds.</summary>
    private async Task<List<MimeMessage>> MailsAsync(int count)
    {
        var deadline = DateTime.UtcNow.AddSeconds(150);
        while (fixture.Sink.Messages.Count < count && DateTime.UtcNow < deadline)
        {
            await Task.Delay(1000);
        }

        await Task.Delay(2000); // none more than expected
        return [.. fixture.Sink.Messages];
    }

    private async Task<int> CreateTicketAsync(string title)
    {
        var page = await SignedInPageAsync(Staff);
        await page.GotoAsync("ticket/new");
        await Assertions.Expect(page.Locator(S.NewTicketHtmlEditor)).ToBeVisibleAsync();
        await page.Locator(S.NewTicketProject).SelectOptionAsync(new SelectOptionValue { Label = "Default" });
        await page.Locator(S.NewTicketTitle).FillAsync($"{TitlePrefix}{title}");
        await page.Locator(S.NewTicketType).SelectOptionAsync("Problem");
        await page.Locator(S.NewTicketCategory).SelectOptionAsync("Hardware");
        await page.Locator(S.NewTicketHtmlEditor).ClickAsync();
        await page.Locator(S.NewTicketHtmlEditor).PressSequentiallyAsync("Since this morning");
        await page.Locator(S.NewTicketOwner).SelectOptionAsync(RegularUserId);
        await page.Locator(S.NewTicketAssignedTo).SelectOptionAsync(AdminUserId);
        await page.Locator(S.NewTicketSubmit).ClickAsync();
        await Assertions.Expect(page.Locator(S.TicketEventTitles)).ToHaveTextAsync(["HelpDesk User created the ticket on behalf of Regular User"]);
        return await TicketIdAsync($"{TitlePrefix}{title}");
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
        for (var attempt = 0; attempt <= 20; attempt++)
        {
            await using var connection = new SqlConnection(fixture.DatabaseConnectionString);
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT TicketId FROM dbo.Tickets WHERE Title = @title;";
            command.Parameters.AddWithValue("@title", title);
            if (await command.ExecuteScalarAsync() is int id)
            {
                return id;
            }

            await Task.Delay(250);
        }

        throw new InvalidOperationException($"No ticket {title}.");
    }

    /// <summary>The ticket's queued items: the content source, the destination, the status, the retries and whether a send date is left.</summary>
    private async Task<List<string>> QueueAsync(int ticketId)
    {
        await using var connection = new SqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = DeliveredSql;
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

    /// <summary>The queue's items of the ticket <c>@id</c> after delivery, one line each, unordered; in the API test of the delivery too.</summary>
    internal const string DeliveredSql =
        """
        SELECT CONCAT(i.ContentSourceType, ' ', d.DestinationAddress, ' ',
            CHOOSE(i.DeliveryStatus + 1, 'Scheduled', 'Sent', 'Retrying', 'Failed', 'Canceled', 'Disabled', 'NotAvailable'),
            ' retries ', i.RetryCount, ' send ', CASE WHEN i.ScheduledSendDate IS NULL THEN 'none' ELSE 'set' END)
        FROM notifications.PushNotificationItems i
        JOIN notifications.PushNotificationDestinations d ON d.DestinationId = i.DestinationId
        WHERE i.ContentSourceId = @id
        """;

    private async Task ExecuteAsync(string sql)
    {
        await using var connection = new SqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }
}
