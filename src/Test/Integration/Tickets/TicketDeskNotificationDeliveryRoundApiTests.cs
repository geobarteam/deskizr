using System.Net;
using System.Text;
using Deskizr.Test.Integration.Parity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// Roadmap item P-022 on the API: one round of the delivery, the one the API's hosted service makes at its start, over items queued before
/// the start (the clock stands still at noon), through the real container on a real database: through SMTP to a local sink of its own,
/// through SendGrid to a stand-in of its API, a refused SMTP send, a destination without a provider and an item not yet due. Each case with
/// its expected value from the original's code (<c>PushNotificationDeliveryManager.cs</c>, <c>Delivery/</c>). Written after the code, for the
/// mutation check (T-2).
/// </summary>
public sealed class TicketDeskNotificationDeliveryRoundApiTests(ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskNotificationDeliveryRoundApiTests> api)
    : IClassFixture<ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskNotificationDeliveryRoundApiTests>>, IAsyncLifetime, IAsyncDisposable
{
    private const int SinkPort = 2528;
    private const int SendGridPort = 2529;
    private const string Mail = """{"Subject":"Ticket #7 : Printer jams","TicketId":7,"ForNewTicket":false,"IsMultiProject":true,"Html":"<p>html body</p>","Text":"text body"}""";

    private readonly SmtpSink _sink = new(SinkPort);
    private readonly ErrorLog _logs = new();

    public async Task InitializeAsync()
    {
        await SeedDatabase.StartAsync(api, ("TicketDesk:DemoModeEnabled", "true"));
        await SeedDatabase.ExecuteAsync(api, NotificationQueueParityFixture.NotificationSettingsSql);
        await SeedDatabase.ExecuteAsync(api,
            """
            INSERT INTO notifications.PushNotificationDestinations (SubscriberName, DestinationAddress, DestinationType, SubscriberId)
            VALUES (N'Admin User', N'555-0100', N'sms', N'64165817-9cb5-472f-8bfb-6a35ca54be6a');
            """);
    }

    public async Task DisposeAsync() => await _sink.DisposeAsync();

    ValueTask IAsyncDisposable.DisposeAsync() => _sink.DisposeAsync();

    /// <summary>
    /// SMTP: the item due is sent to its destination with the subscriber's name, from the configured sender, with its text and HTML bodies,
    /// and is sent with no send date left; the destination of another type has no provider and is not available; the item not yet due stays.
    /// </summary>
    [Fact]
    [Trait("Item", "P-022")]
    public async Task A_round_sends_the_items_due_through_smtp()
    {
        await QueueAsync(Smtp(), ("admin@example.com", "11:00"), ("555-0100", "11:30"), ("staff@example.com", "13:00"));

        await using (await StartAsync())
        {
            await UntilAsync(async () => (await ItemsAsync()).Contains("555-0100 NotAvailable retries 0 send none"));
        }

        (await ItemsAsync()).ShouldBe(["555-0100 NotAvailable retries 0 send none", "admin@example.com Sent retries 0 send none", "staff@example.com Scheduled retries 0 send set"]);
        var mail = _sink.Messages.ShouldHaveSingleItem();
        $"{mail.To.Single()} from {mail.From.Single()}: {mail.Subject}".ShouldBe("\"Admin User\" <admin@example.com> from \"TicketDesk\" <helpdesk@example.com>: Ticket #7 : Printer jams");
        mail.TextBody.ShouldBe("text body");
        mail.HtmlBody.ShouldBe("<p>html body</p>");
    }

    /// <summary>
    /// DEV-47 (security review of 2026-12-20, F-1): a refused SMTP send counts as a failed attempt of its item, under the retry rules, and the
    /// round goes on to the next item, where the original's exception ends the round and blocks every later mail. F-13: the failure is
    /// logged with the exception's type and the item's id, never the recipient.
    /// </summary>
    [Fact]
    [Trait("Item", "P-022")]
    [Trait("Deviation", "DEV-47")]
    public async Task A_refused_smtp_send_is_a_failed_attempt_and_the_next_item_is_sent()
    {
        _sink.Refused["admin@example.com"] = true;
        await QueueAsync(Smtp(), ("admin@example.com", "11:00"), ("staff@example.com", "11:30"));
        using var log = new CollectingLog(LogLevel.Warning);

        await using (await StartAsync(log))
        {
            await UntilAsync(async () => (await ItemsAsync()).Contains("staff@example.com Sent retries 0 send none"));
        }

        (await ItemsAsync()).ShouldBe(["admin@example.com Failed retries 6 send none", "staff@example.com Sent retries 0 send none"]);
        _sink.Messages.ShouldHaveSingleItem().To.Single().ToString().ShouldContain("staff@example.com");
        log.Lines.ShouldContain(line => line.StartsWith("Warning: A notification send failed with Smtp", StringComparison.Ordinal) && line.Contains(" for item "));
        log.Lines.ShouldNotContain(line => line.Contains("admin@example.com"));
    }

    /// <summary>
    /// DEV-47: an address the platform's <c>MailAddress</c> refuses fails its item's send before any SMTP exchange; that is a failed attempt
    /// of the item under the retry rules too, and the next item is sent. The log names the exception's type and the item, never the address.
    /// </summary>
    [Fact]
    [Trait("Item", "P-022")]
    [Trait("Deviation", "DEV-47")]
    public async Task An_address_mailaddress_refuses_is_a_failed_attempt_and_the_next_item_is_sent()
    {
        await SeedDatabase.ExecuteAsync(api,
            """
            INSERT INTO notifications.PushNotificationDestinations (SubscriberName, DestinationAddress, DestinationType, SubscriberId)
            VALUES (N'Admin User', N'not an address', N'email', N'64165817-9cb5-472f-8bfb-6a35ca54be6a');
            """);
        await QueueAsync(Smtp(), ("not an address", "11:00"), ("admin@example.com", "11:30"));
        using var log = new CollectingLog(LogLevel.Warning);

        await using (await StartAsync(log))
        {
            await UntilAsync(async () => (await ItemsAsync()).Contains("admin@example.com Sent retries 0 send none"));
        }

        (await ItemsAsync()).ShouldBe(["admin@example.com Sent retries 0 send none", "not an address Failed retries 6 send none"]);
        _sink.Messages.ShouldHaveSingleItem().To.Single().ToString().ShouldContain("admin@example.com");
        log.Lines.ShouldContain(line => line.StartsWith("Warning: A notification send failed with FormatException for item ", StringComparison.Ordinal));
        log.Lines.ShouldNotContain(line => line.Contains("not an address"));
    }

    /// <summary>
    /// DEV-47 and F-13 on the gateway itself, in the test's own thread: a refused SMTP send answers not sent and logs the exception's type and
    /// the item's id; a subject with line breaks goes out on one line.
    /// </summary>
    [Fact]
    [Trait("Item", "P-022")]
    [Trait("Deviation", "DEV-47")]
    public async Task The_gateway_answers_a_refused_send_as_not_sent_and_sends_a_subject_on_one_line()
    {
        _sink.Refused["refused@example.com"] = true;
        using var log = new CollectingLog(LogLevel.Warning);
        using var factory = LoggerFactory.Create(builder => builder.AddProvider(log));
        var gateway = new Deskizr.Application.Tickets.Infrastructure.NotificationDeliveryGateway(
            new Deskizr.Application.Tickets.Infrastructure.SendGridSetting(null), factory.CreateLogger<Deskizr.Application.Tickets.Infrastructure.NotificationDeliveryGateway>());
        var smtp = new Deskizr.Application.Tickets.Domain.DeliveryProviderSetting(Deskizr.Application.Tickets.Domain.DeliveryProviderKind.Smtp, true,
            System.Text.Json.Nodes.JsonNode.Parse("""{"SmtpServer":"localhost","SmtpPort":2528,"SmtpFromAddress":"helpdesk@example.com"}""")!.AsObject());
        var mail = new Deskizr.Application.Tickets.Domain.QueuedMail("Ticket #7 : Printer\r\njams", 7, false, false, "<p>html</p>", "text");

        var refused = await gateway.SendAsync(41, smtp, mail, new Deskizr.Application.Tickets.Domain.DeliveryDestination("email", "refused@example.com", "Refused Person"), CancellationToken.None);
        var sent = await gateway.SendAsync(42, smtp, mail, new Deskizr.Application.Tickets.Domain.DeliveryDestination("email", "staff@example.com", "HelpDesk User"), CancellationToken.None);

        (refused, sent).ShouldBe((false, true));
        log.Lines.ShouldBe(["Warning: A notification send failed with SmtpFailedRecipientException for item 41."]);
        _sink.Messages.ShouldHaveSingleItem().Subject.ShouldBe("Ticket #7 : Printer jams");
    }

    /// <summary>F-13: a round that fails is logged with the exception's type only, never its message, which may name a recipient.</summary>
    [Fact]
    [Trait("Item", "P-022")]
    public async Task A_failed_round_is_logged_with_the_exceptions_type_only()
    {
        await QueueAsync(Smtp(), ("admin@example.com", "11:00"));
        await SeedDatabase.ExecuteAsync(api, """
            ALTER TABLE notifications.PushNotificationItems NOCHECK CONSTRAINT ALL;
            UPDATE notifications.PushNotificationItems SET DestinationId = 999999;
            """);
        using var log = new CollectingLog(LogLevel.Error);

        await using (await StartAsync(log))
        {
            await Eventually.UntilAsync(() => log.Lines.Count > 0, TimeSpan.FromSeconds(30));
        }

        await SeedDatabase.ExecuteAsync(api, "DELETE FROM notifications.PushNotificationItems; ALTER TABLE notifications.PushNotificationItems WITH CHECK CHECK CONSTRAINT ALL;");
        log.Lines.ShouldBe(["Error: A round of the notification delivery failed with InvalidOperationException."]);
    }

    /// <summary>DEV-47 (F-1): a queued subject with a line break, queued before the queue made it one line, is sent with a subject of one line.</summary>
    [Fact]
    [Trait("Item", "P-022")]
    [Trait("Deviation", "DEV-47")]
    public async Task A_subject_with_a_line_break_is_sent_on_one_line()
    {
        await QueueAsync(Smtp(), ("admin@example.com", "11:00"));
        await SeedDatabase.ExecuteAsync(api, """UPDATE notifications.PushNotificationItems SET MessageContent = N'{"Subject":"Ticket #7 : Printer\r\nBcc: someone@example.org","TicketId":7,"ForNewTicket":false,"IsMultiProject":true}';""");

        await using (await StartAsync())
        {
            await UntilAsync(async () => (await ItemsAsync()).Contains("admin@example.com Sent retries 0 send none"));
        }

        var mail = _sink.Messages.ShouldHaveSingleItem();
        mail.Subject.ShouldBe("Ticket #7 : Printer Bcc: someone@example.org");
        mail.Bcc.ShouldBeEmpty();
    }

    /// <summary>
    /// SendGrid: the HTML body only, to the destination with the subscriber's name, from the configured sender, with click tracking as
    /// configured, through the API key; sent whatever the API answers.
    /// </summary>
    [Fact]
    [Trait("Item", "P-022")]
    public async Task A_round_sends_the_items_due_through_sendgrid()
    {
        using var standIn = new HttpListener();
        standIn.Prefixes.Add($"http://localhost:{SendGridPort}/");
        standIn.Start();
        var received = AnswerOnceAsync(standIn);
        await QueueAsync(
            """[{"ProviderAssemblyQualifiedName":"TicketDesk.PushNotifications.Delivery.SendGridDeliveryProvider, TicketDesk.PushNotifications","IsEnabled":true,"ProviderConfigurationData":{"ApiKey":"test-key","FromAddress":"helpdesk@example.com","FromDisplayName":"TicketDesk","EnableClickTracking":true,"EnableOpenTracking":false}}]""",
            ("admin@example.com", "11:00"));

        await using (await StartAsync(("TicketDesk:SendGridHost", $"http://localhost:{SendGridPort}")))
        {
            var (path, authorization, body) = await received.WaitAsync(TimeSpan.FromSeconds(60));
            path.ShouldBe("/v3/mail/send");
            authorization.ShouldBe("Bearer test-key");
            body.ShouldContain("\"from\":{\"name\":\"TicketDesk\",\"email\":\"helpdesk@example.com\"}");
            body.ShouldContain("\"to\":[{\"name\":\"Admin User\",\"email\":\"admin@example.com\"}]");
            body.ShouldContain("\"subject\":\"Ticket #7 : Printer jams\"");
            body.ShouldContain("\"content\":[{\"type\":\"text/html\",\"value\":\"\\u003Cp\\u003Ehtml body\\u003C/p\\u003E\"}]");
            body.ShouldContain("\"click_tracking\":{\"enable\":true}");
            await UntilAsync(async () => (await ItemsAsync()).Contains("admin@example.com Sent retries 0 send none"));
        }

        (await ItemsAsync()).ShouldBe(["admin@example.com Sent retries 0 send none"]);
    }

    /// <summary>
    /// SendGrid with open tracking on: the original's message has no open tracking to switch on, so every send fails. Each retry moves the
    /// send date by the interval XOR the count (11:02, 11:05, 11:05, 11:06, 11:12, 11:19), each still due at noon, so the same round takes
    /// the item again until its sixth retry fails it, with no send date left, as the original's loop does.
    /// </summary>
    [Fact]
    [Trait("Item", "P-022")]
    public async Task A_sendgrid_send_with_open_tracking_fails_and_is_retried_in_the_round_until_it_fails()
    {
        await QueueAsync(
            """[{"ProviderAssemblyQualifiedName":"TicketDesk.PushNotifications.Delivery.SendGridDeliveryProvider, TicketDesk.PushNotifications","IsEnabled":true,"ProviderConfigurationData":{"ApiKey":"test-key","FromAddress":"helpdesk@example.com","FromDisplayName":"TicketDesk","EnableOpenTracking":true}}]""",
            ("admin@example.com", "11:00"));

        await using (await StartAsync(("TicketDesk:SendGridHost", $"http://localhost:{SendGridPort}")))
        {
            await UntilAsync(async () => (await ItemsAsync()).Contains("admin@example.com Failed retries 6 send none"));
        }

        (await ItemsAsync()).ShouldBe(["admin@example.com Failed retries 6 send none"]);
    }

    /// <summary>In demo mode nothing is delivered, as the original configures no notification work then (<c>Startup.PushNotifications.cs:40-46</c>).</summary>
    [Fact]
    [Trait("Item", "P-022")]
    public async Task In_demo_mode_nothing_is_delivered()
    {
        await QueueAsync(Smtp(), ("admin@example.com", "11:00"));

        await using (await StartAsync(("TicketDesk:DemoModeEnabled", "true")))
        {
            // a send or a change of the item, if one comes
            await Eventually.UntilAsync(
                async () => !_sink.Messages.IsEmpty || !(await ItemsAsync()).SequenceEqual(["admin@example.com Scheduled retries 0 send set"]),
                TimeSpan.FromSeconds(5),
                TimeSpan.FromMilliseconds(250));
        }

        (await ItemsAsync()).ShouldBe(["admin@example.com Scheduled retries 0 send set"]);
        _sink.Messages.ShouldBeEmpty();
    }

    /// <summary>A queued mail without bodies (queued before its bodies were stored) is sent with empty ones.</summary>
    [Fact]
    [Trait("Item", "P-022")]
    public async Task A_queued_mail_without_bodies_is_sent_with_empty_ones()
    {
        await QueueAsync(Smtp(), ("admin@example.com", "11:00"));
        await SeedDatabase.ExecuteAsync(api, """UPDATE notifications.PushNotificationItems SET MessageContent = N'{"Subject":"Ticket #7 : Printer jams","TicketId":7,"ForNewTicket":false,"IsMultiProject":true}';""");

        await using (await StartAsync())
        {
            await UntilAsync(async () => (await ItemsAsync()).Contains("admin@example.com Sent retries 0 send none"));
        }

        var mail = _sink.Messages.ShouldHaveSingleItem();
        (mail.TextBody ?? string.Empty).ShouldBeEmpty();
        (mail.HtmlBody ?? string.Empty).ShouldBeEmpty();
    }

    /// <summary>SendGrid unreachable: the send fails, so the item is retried in the round until it fails, as with any failure the original catches.</summary>
    [Fact]
    [Trait("Item", "P-022")]
    public async Task An_unreachable_sendgrid_fails_the_send_and_the_item_is_retried_until_it_fails()
    {
        await QueueAsync(
            """[{"ProviderAssemblyQualifiedName":"TicketDesk.PushNotifications.Delivery.SendGridDeliveryProvider, TicketDesk.PushNotifications","IsEnabled":true,"ProviderConfigurationData":{"ApiKey":"test-key","FromAddress":"helpdesk@example.com","FromDisplayName":"TicketDesk"}}]""",
            ("admin@example.com", "11:00"));

        await using (await StartAsync(("TicketDesk:SendGridHost", $"http://localhost:{SendGridPort}")))
        {
            await UntilAsync(async () => (await ItemsAsync()).Contains("admin@example.com Failed retries 6 send none"));
        }

        (await ItemsAsync()).ShouldBe(["admin@example.com Failed retries 6 send none"]);
    }

    /// <summary>After the round at start, a round comes every delivery interval and sends what became due since.</summary>
    [Fact]
    [Trait("Item", "P-022")]
    public async Task A_round_comes_every_delivery_interval()
    {
        await QueueAsync(Smtp());
        var time = new Microsoft.Extensions.Time.Testing.FakeTimeProvider(DateTimeOffset.UtcNow);
        await using var host = api.WithWebHostBuilder(builder => builder.ConfigureServices(services => services.AddSingleton<TimeProvider>(time)));
        _ = host.Server;
        await Eventually.UntilAsync(() => !_sink.Messages.IsEmpty, TimeSpan.FromSeconds(3)); // the round at start, with nothing due: a send, if one comes
        await QueueAsync(Smtp(), ("admin@example.com", "11:00"));

        time.Advance(TimeSpan.FromMinutes(600));
        await UntilAsync(async () => (await ItemsAsync()).Contains("admin@example.com Sent retries 0 send none"));

        (await ItemsAsync()).ShouldBe(["admin@example.com Sent retries 0 send none"]);
    }

    /// <summary>With a user name the SMTP client gets credentials; a server that asks for none (the sink) takes the mail all the same.</summary>
    [Fact]
    [Trait("Item", "P-022")]
    public async Task A_configured_smtp_user_name_still_delivers_to_a_server_that_asks_no_sign_in()
    {
        await QueueAsync(Smtp("\"SmtpUserName\":\"desk\",\"SmtpPassword\":\"not-a-secret\","), ("admin@example.com", "11:00"));

        await using (await StartAsync())
        {
            await UntilAsync(async () => (await ItemsAsync()).Contains("admin@example.com Sent retries 0 send none"));
        }

        _sink.Messages.ShouldHaveSingleItem();
    }

    /// <summary>SendGrid with a queued mail without bodies: an empty HTML content.</summary>
    [Fact]
    [Trait("Item", "P-022")]
    public async Task A_queued_mail_without_bodies_is_sent_through_sendgrid_with_an_empty_html_content()
    {
        using var standIn = new HttpListener();
        standIn.Prefixes.Add($"http://localhost:{SendGridPort}/");
        standIn.Start();
        var received = AnswerOnceAsync(standIn);
        await QueueAsync(
            """[{"ProviderAssemblyQualifiedName":"TicketDesk.PushNotifications.Delivery.SendGridDeliveryProvider, TicketDesk.PushNotifications","IsEnabled":true,"ProviderConfigurationData":{"ApiKey":"test-key","FromAddress":"helpdesk@example.com","FromDisplayName":"TicketDesk"}}]""",
            ("admin@example.com", "11:00"));
        await SeedDatabase.ExecuteAsync(api, """UPDATE notifications.PushNotificationItems SET MessageContent = N'{"Subject":"Ticket #7 : Printer jams","TicketId":7,"ForNewTicket":false,"IsMultiProject":true}';""");

        await using (await StartAsync(("TicketDesk:SendGridHost", $"http://localhost:{SendGridPort}")))
        {
            (await received.WaitAsync(TimeSpan.FromSeconds(60))).Body.ShouldContain("\"content\":[{\"type\":\"text/html\",\"value\":\"\"}]");
        }
    }

    /// <summary>
    /// Settings that cannot be read stop the delivery at start (the failure logged), and the API goes on: nothing is sent (DEV-15). The log
    /// names the exception's type only, never the exception itself, whose message may name a recipient (F-13).
    /// </summary>
    [Fact]
    [Trait("Item", "P-022")]
    public async Task Unreadable_settings_stop_the_delivery_and_the_api_goes_on()
    {
        const string StartFailed = "Error: The notification delivery could not start with ";
        await QueueAsync(Smtp(), ("admin@example.com", "11:00"));
        await SeedDatabase.ExecuteAsync(api, "UPDATE notifications.ApplicationPushNotificationSettings SET PushNotificationSettingsJson = N'not json';");
        using var log = new CollectingLog(LogLevel.Error);

        await using (var host = await StartAsync(log))
        {
            await Eventually.UntilAsync(() => log.Lines.Any(line => line.StartsWith("Error: The notification delivery could not start", StringComparison.Ordinal)), TimeSpan.FromSeconds(30));
            using var client = host.CreateClient();
            (await client.GetAsync("/health/live")).StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        (await ItemsAsync()).ShouldBe(["admin@example.com Scheduled retries 0 send set"]);
        log.Lines.Where(line => line.Contains("delivery", StringComparison.Ordinal)).ShouldBe([StartFailed + "JsonReaderException."]);
    }

    /// <summary>The reads the delivery and the rendering need: a destination by its id, not found for an unknown one; the site root of the client settings.</summary>
    [Fact]
    [Trait("Item", "P-022")]
    public async Task The_destination_and_the_site_root_are_read_from_the_store()
    {
        await using var host = await StartAsync(("TicketDesk:DemoModeEnabled", "true"));
        await SeedDatabase.ExecuteAsync(api, """UPDATE dbo.ApplicationSettings SET ClientSettingsJson = N'{"Settings":{"DefaultSiteRootUrl":"https://help.example.com/"}}';""");
        await using var scope = host.Services.CreateAsyncScope();

        var unknown = await scope.ServiceProvider.GetRequiredService<Deskizr.Application.Users.Queries.GetNotificationDestination.IGetNotificationDestinationQuery>()
            .Execute(new Deskizr.Contracts.Users.GetNotificationDestination(999_999), CancellationToken.None);
        var root = await scope.ServiceProvider.GetRequiredService<Deskizr.Application.Tickets.Domain.INotificationQueueRepository>().SiteRootUrlAsync(CancellationToken.None);

        unknown.IsLeft.ShouldBeTrue();
        unknown.IfRight(_ => throw new InvalidOperationException()).Message.ShouldBe("No notification destination 999999.");
        root.ShouldBe("https://help.example.com/");
    }

    /// <summary>Without the TicketDesk application's settings row the site root is empty, as the original's <c>DefaultSiteRootUrl</c> without settings.</summary>
    [Fact]
    [Trait("Item", "P-022")]
    public async Task The_site_root_is_empty_without_application_settings()
    {
        await using var host = await StartAsync(("TicketDesk:DemoModeEnabled", "true"));
        await SeedDatabase.ExecuteAsync(api, "UPDATE dbo.ApplicationSettings SET ApplicationName = N'Elsewhere' WHERE ApplicationName = N'TicketDesk';");
        await using var scope = host.Services.CreateAsyncScope();

        var root = await scope.ServiceProvider.GetRequiredService<Deskizr.Application.Tickets.Domain.INotificationQueueRepository>().SiteRootUrlAsync(CancellationToken.None);
        await SeedDatabase.ExecuteAsync(api, "UPDATE dbo.ApplicationSettings SET ApplicationName = N'TicketDesk' WHERE ApplicationName = N'Elsewhere';");

        root.ShouldBe(string.Empty);
    }

    private static string Smtp(string extra = "") =>
        """[{"ProviderAssemblyQualifiedName":"TicketDesk.PushNotifications.Delivery.SmtpDeliveryProvider, TicketDesk.PushNotifications","IsEnabled":true,"ProviderConfigurationData":{"""
        + extra + "\"SmtpServer\":\"localhost\",\"SmtpPort\":2528,\"SmtpFromAddress\":\"helpdesk@example.com\",\"SmtpFromDisplayName\":\"TicketDesk\"}}]";

    /// <summary>The settings on, with these providers and a delivery interval of ten hours, and an item per destination address, due at its time of the clock's day.</summary>
    private Task QueueAsync(string providers, params (string Address, string Due)[] items) => SeedDatabase.ExecuteAsync(api,
        $"""
        DELETE FROM notifications.TicketPushNotificationItems;
        DELETE FROM notifications.PushNotificationItems;
        UPDATE notifications.ApplicationPushNotificationSettings SET PushNotificationSettingsJson =
            N'{"{"}"DeliveryProviderSettings":{providers},"IsEnabled":true,"DeliveryIntervalMinutes":600,"RetryAttempts":5,"RetryIntervalMinutes":2{"}"}';
        {string.Concat(items.Select(item => $"""
            INSERT INTO notifications.PushNotificationItems (ContentSourceId, ContentSourceType, SubscriberId, DestinationId, CreatedDate, ScheduledSendDate, DeliveryStatus, RetryCount, MessageContent)
            SELECT 7, N'ticket', d.SubscriberId, d.DestinationId, '2026-01-01T{item.Due}:00+00:00', '2026-01-01T{item.Due}:00+00:00', 0, 0, N'{Mail}'
            FROM notifications.PushNotificationDestinations d WHERE d.DestinationAddress = N'{item.Address}' AND d.SubscriberId <> N'new ticket broadcast';
            """))}
        """);

    private Task<WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program>> StartAsync(params (string Key, string Value)[] settings) => StartAsync(null, settings);

    private async Task<WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program>> StartAsync(ILoggerProvider? log, params (string Key, string Value)[] settings)
    {
        var host = api.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services => services.AddSingleton<ILoggerProvider>(log ?? _logs));
            foreach (var (key, value) in settings)
            {
                builder.UseSetting(key, value);
            }
        });
        _ = host.Server;
        await Task.Yield();
        return host;
    }

    private Task<List<string>> ItemsAsync() => LinesAsync(
        """
        SELECT CONCAT(d.DestinationAddress, ' ', CHOOSE(i.DeliveryStatus + 1, 'Scheduled', 'Sent', 'Retrying', 'Failed', 'Canceled', 'Disabled', 'NotAvailable'),
            ' retries ', i.RetryCount, ' send ', CASE WHEN i.ScheduledSendDate IS NULL THEN 'none' ELSE 'set' END)
        FROM notifications.PushNotificationItems i JOIN notifications.PushNotificationDestinations d ON d.DestinationId = i.DestinationId
        ORDER BY d.DestinationAddress;
        """);

    private Task<List<string>> LinesAsync(string sql) => SeedDatabase.LinesAsync(api, sql);

    private static Task<bool> UntilAsync(Func<Task<bool>> condition) => Eventually.UntilAsync(condition, TimeSpan.FromSeconds(30), TimeSpan.FromMilliseconds(200));

    /// <summary>The stand-in of SendGrid's API: one request kept (its path, its authorization and its body) and answered 202.</summary>
    private static async Task<(string Path, string? Authorization, string Body)> AnswerOnceAsync(HttpListener listener)
    {
        var context = await listener.GetContextAsync();
        using var reader = new StreamReader(context.Request.InputStream, Encoding.UTF8);
        var body = await reader.ReadToEndAsync();
        context.Response.StatusCode = 202;
        context.Response.Close();
        return (context.Request.Url!.AbsolutePath, context.Request.Headers["Authorization"], body);
    }

    /// <summary>The API's log lines of level error, kept for the failures DEV-15 logs.</summary>
    private sealed class ErrorLog : ILoggerProvider, ILogger
    {
        private readonly System.Collections.Concurrent.ConcurrentQueue<string> _errors = new();

        public IReadOnlyCollection<string> Errors => _errors;

        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Error;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            ArgumentNullException.ThrowIfNull(formatter);
            if (IsEnabled(logLevel))
            {
                _errors.Enqueue(formatter(state, exception));
            }
        }

        public void Dispose()
        {
        }
    }
}
