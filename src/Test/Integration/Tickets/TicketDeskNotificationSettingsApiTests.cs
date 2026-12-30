using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Contracts.Tickets;
using Deskizr.Contracts.Users;
using Deskizr.Test.Integration.Parity;
using Microsoft.AspNetCore.Mvc.Testing;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// Roadmap item P-021 on the API: when the notification queue runs (<c>App_Start/Startup.PushNotifications.cs:38-96</c>): its settings stored
/// with their defaults when none are, and nothing queued while they say off, or in demo mode. Written after the code, for the mutation
/// check's survivors (T-2).
/// </summary>
public sealed class TicketDeskNotificationSettingsApiTests(ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskNotificationSettingsApiTests> api)
    : IClassFixture<ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskNotificationSettingsApiTests>>
{
    [Fact]
    [Trait("Item", "P-021")]
    public async Task Without_settings_the_defaults_are_stored_and_nothing_is_queued()
    {
        await SeedDatabase.StartAsync(api, ("TicketDesk:DemoModeEnabled", "true"));
        await SeedDatabase.ExecuteAsync(api, NotificationQueueParityFixture.NotificationSettingsSql + "DELETE FROM notifications.ApplicationPushNotificationSettings;");

        await CommentAsync(api.WithWebHostBuilder(_ => { }));

        (await SeedDatabase.LinesAsync(api, "SELECT PushNotificationSettingsJson FROM notifications.ApplicationPushNotificationSettings WHERE ApplicationName = N'TicketDesk';"))
            .ShouldBe([ApplicationPushNotificationSetting.DefaultJson]);
        (await SeedDatabase.LinesAsync(api, "SELECT CONVERT(nvarchar(10), COUNT(*)) FROM notifications.PushNotificationItems;")).ShouldBe(["0"]);
        (await SeedDatabase.LinesAsync(api, "SELECT SubscriberId FROM notifications.SubscriberPushNotificationSettings WHERE SubscriberId = N'new ticket broadcast';")).ShouldBeEmpty();
    }

    [Fact]
    [Trait("Item", "P-021")]
    public async Task In_demo_mode_nothing_is_queued_with_the_settings_on()
    {
        await SeedDatabase.StartAsync(api, ("TicketDesk:DemoModeEnabled", "true"));
        await SeedDatabase.ExecuteAsync(api, NotificationQueueParityFixture.NotificationSettingsSql);

        await CommentAsync(api.WithWebHostBuilder(builder => builder.UseSetting("TicketDesk:DemoModeEnabled", "true")));

        (await SeedDatabase.LinesAsync(api, "SELECT CONVERT(nvarchar(10), COUNT(*)) FROM notifications.PushNotificationItems;")).ShouldBe(["0"]);
    }

    /// <summary>
    /// A subscriber without notification settings has the defaults, on and without a destination (<c>GetSettingsForUser</c>): nothing is
    /// queued for them, while the other subscriber of the ticket gets their item.
    /// </summary>
    [Fact]
    [Trait("Item", "P-021")]
    public async Task A_subscriber_without_settings_gets_no_item()
    {
        await SeedDatabase.StartAsync(api, ("TicketDesk:DemoModeEnabled", "true"));
        await SeedDatabase.ExecuteAsync(api, NotificationQueueParityFixture.NotificationSettingsSql + """
            UPDATE notifications.SubscriberPushNotificationSettings SET IsEnabled = 1 WHERE SubscriberId = N'17f78f38-fa68-445f-90de-38896140db28';
            INSERT INTO dbo.TicketSubscribers (TicketId, SubscriberId) SELECT t.TicketId, N'72bdddfb-805a-4883-94b9-aa494f5f52dc' FROM dbo.Tickets t
                WHERE t.Title = N'Test Ticket A' AND NOT EXISTS (SELECT 1 FROM dbo.TicketSubscribers s WHERE s.TicketId = t.TicketId AND s.SubscriberId = N'72bdddfb-805a-4883-94b9-aa494f5f52dc');
            DELETE FROM notifications.PushNotificationDestinations WHERE SubscriberId = N'72bdddfb-805a-4883-94b9-aa494f5f52dc';
            DELETE FROM notifications.SubscriberPushNotificationSettings WHERE SubscriberId = N'72bdddfb-805a-4883-94b9-aa494f5f52dc';
            """);

        await CommentAsync(api.WithWebHostBuilder(_ => { }));

        (await SeedDatabase.LinesAsync(api, "SELECT d.DestinationAddress FROM notifications.PushNotificationItems i JOIN notifications.PushNotificationDestinations d ON d.DestinationId = i.DestinationId WHERE i.ContentSourceType = N'ticket';"))
            .ShouldBe(["user@example.com"]);
    }

    /// <summary>
    /// Anti-noise off: without consolidation an item is due at once, and without the exclusion the writer's own event is not cancelled, so
    /// the administrator gets an item of their own comment; an item still scheduled for another ticket takes no event of this one.
    /// </summary>
    [Fact]
    [Trait("Item", "P-021")]
    public async Task Without_anti_noise_the_writer_is_notified_at_once_and_another_tickets_item_is_left()
    {
        await SeedDatabase.StartAsync(api, ("TicketDesk:DemoModeEnabled", "true"));
        await SeedDatabase.ExecuteAsync(api, NotificationQueueParityFixture.NotificationSettingsSql + """
            DELETE FROM dbo.TicketEventNotifications WHERE SubscriberId = N'72bdddfb-805a-4883-94b9-aa494f5f52dc';
            DELETE FROM dbo.TicketSubscribers WHERE SubscriberId = N'72bdddfb-805a-4883-94b9-aa494f5f52dc';
            UPDATE notifications.ApplicationPushNotificationSettings SET PushNotificationSettingsJson =
                REPLACE(REPLACE(PushNotificationSettingsJson, N'"IsConsolidationEnabled":true', N'"IsConsolidationEnabled":false'), N'"ExcludeSubscriberEvents":true', N'"ExcludeSubscriberEvents":false');
            INSERT INTO notifications.PushNotificationItems (ContentSourceId, ContentSourceType, SubscriberId, DestinationId, CreatedDate, ScheduledSendDate, DeliveryStatus, RetryCount, MessageContent)
                SELECT t.TicketId, N'ticket', d.SubscriberId, d.DestinationId, SYSDATETIMEOFFSET(), SYSDATETIMEOFFSET(), 0, 0, N'{}'
                FROM dbo.Tickets t CROSS JOIN notifications.PushNotificationDestinations d WHERE t.Title = N'Test Ticket B' AND d.DestinationAddress = N'admin@example.com';
            INSERT INTO notifications.TicketPushNotificationItems (PushNotificationItemId, TicketEventsList, CanceledEventsList) VALUES (SCOPE_IDENTITY(), N'1', N'');
            """);

        await CommentAsync(api.WithWebHostBuilder(_ => { }));

        var ticketA = (await SeedDatabase.LinesAsync(api, "SELECT CONVERT(nvarchar(10), TicketId) FROM dbo.Tickets WHERE Title = N'Test Ticket A';")).Single();
        var queue = await SeedDatabase.LinesAsync(api, NotificationQueueParityTests.QueueSql.Replace("@id", ticketA, StringComparison.Ordinal));
        queue.Sort(StringComparer.Ordinal);
        queue.ShouldBe(["ticket admin@example.com Scheduled events 1 canceled 0 retries 0 after 0", "ticket user@example.com Disabled events 1 canceled 0 retries 0 after none"]);
        (await SeedDatabase.LinesAsync(api, "SELECT TicketEventsList FROM notifications.TicketPushNotificationItems i JOIN notifications.PushNotificationItems p ON p.PushNotificationItemId = i.PushNotificationItemId JOIN dbo.Tickets t ON t.TicketId = p.ContentSourceId WHERE t.Title = N'Test Ticket B';"))
            .ShouldBe(["1"]);
    }

    /// <summary>
    /// A help desk user who also holds another role is still one of the role's members (<c>TdIdentityExtensions.cs:27</c>, the role's own
    /// list of users), so the new ticket broadcast keeps their destination at the start. Every demo user has one role. Written after the
    /// code, for a mutation survivor (T-2).
    /// </summary>
    [Fact]
    [Trait("Item", "P-021")]
    public async Task A_help_desk_user_with_a_second_role_stays_a_destination_of_the_new_ticket_broadcast()
    {
        await SeedDatabase.StartAsync(api, ("TicketDesk:DemoModeEnabled", "true"));
        await SeedDatabase.ExecuteAsync(api, NotificationQueueParityFixture.NotificationSettingsSql + """
            INSERT INTO dbo.IdentityUserRoles (UserId, RoleId) SELECT u.Id, r.Id FROM dbo.IdentityUsers u CROSS JOIN dbo.IdentityRoles r
                WHERE u.UserName = N'staff@example.com' AND r.Name = N'TdInternalUsers';
            """);

        await CommentAsync(api.WithWebHostBuilder(_ => { }));

        (await SeedDatabase.LinesAsync(api, "SELECT DestinationAddress FROM notifications.PushNotificationDestinations WHERE SubscriberId = N'new ticket broadcast' ORDER BY DestinationAddress;"))
            .ShouldBe(["admin@example.com", "staff@example.com"]);
    }

    /// <summary>
    /// P-023, DEV-39: with the new ticket broadcast sent to a custom address, a second start finds its destination already there and adds
    /// none, so the queue stays on and the second start's comment is queued; the original fails at that restart on the unique index.
    /// </summary>
    [Fact]
    [Trait("Item", "P-023")]
    public async Task A_second_start_with_a_custom_broadcast_address_keeps_the_queue_on()
    {
        await SeedDatabase.StartAsync(api, ("TicketDesk:DemoModeEnabled", "true"));
        await SeedDatabase.ExecuteAsync(api, NotificationQueueParityFixture.NotificationSettingsSql + """
            UPDATE notifications.ApplicationPushNotificationSettings SET PushNotificationSettingsJson = REPLACE(REPLACE(REPLACE(PushNotificationSettingsJson,
                N'"BroadcastMode":0', N'"BroadcastMode":1'), N'"SendToCustomEmailAddress":null', N'"SendToCustomEmailAddress":"helpdesk@example.com"'),
                N'"SendToCustomEmailDisplayName":null', N'"SendToCustomEmailDisplayName":"Help Desk"');
            """);
        await CommentAsync(api.WithWebHostBuilder(_ => { }));
        await SeedDatabase.ExecuteAsync(api, "DELETE FROM notifications.TicketPushNotificationItems; DELETE FROM notifications.PushNotificationItems;");

        await CommentAsync(api.WithWebHostBuilder(_ => { }));

        (await SeedDatabase.LinesAsync(api, "SELECT CONVERT(nvarchar(10), COUNT(*)) FROM notifications.PushNotificationItems WHERE ContentSourceType = N'ticket';")).ShouldNotBe(["0"]);
        (await SeedDatabase.LinesAsync(api, "SELECT DestinationAddress FROM notifications.PushNotificationDestinations WHERE SubscriberId = N'new ticket broadcast';"))
            .ShouldBe(["helpdesk@example.com"]);
    }

    /// <summary>
    /// P-023, DEV-40: a save to all staff and then a save with a custom address, with notifications off at the start, queue a new ticket's
    /// broadcast for the custom address alone; the original's restart after the first save adds admin and staff as well. Written after the
    /// code (T-2).
    /// </summary>
    [Fact]
    [Trait("Item", "P-023")]
    public async Task A_save_to_all_staff_then_to_a_custom_address_broadcasts_a_new_ticket_to_the_custom_address_only()
    {
        await SeedDatabase.StartAsync(api, ("TicketDesk:DemoModeEnabled", "true"));
        await SeedDatabase.ExecuteAsync(api, NotificationQueueParityFixture.NotificationSettingsSql
            + "UPDATE notifications.ApplicationPushNotificationSettings SET PushNotificationSettingsJson = REPLACE(PushNotificationSettingsJson, N'\"IsEnabled\":true,\"IsBackgroundQueueEnabled\"', N'\"IsEnabled\":false,\"IsBackgroundQueueEnabled\"');");

        await using var host = api.WithWebHostBuilder(_ => { });
        using var client = await SignedInClientAsync(host);
        await SaveAsync(client, broadcastMode: 0, address: null, displayName: null);
        await SaveAsync(client, broadcastMode: 1, address: "helpdesk@example.com", displayName: "Help Desk");
        var projectId = (await SeedDatabase.LinesAsync(api, "SELECT CONVERT(nvarchar(10), ProjectId) FROM dbo.Projects WHERE ProjectName = N'Default';")).Single();
        using var created = await client.PostAsJsonAsync("/api/ticket/new", new NewTicket
        {
            ProjectId = int.Parse(projectId, System.Globalization.CultureInfo.InvariantCulture),
            Title = "P023 Printer jam",
            TicketType = "Problem",
            Category = "Hardware",
            Details = "The printer jams.",
            IsHtml = true,
        });
        created.StatusCode.ShouldBe(HttpStatusCode.OK);
        const string Broadcast = "SELECT d.DestinationAddress FROM notifications.PushNotificationItems i JOIN notifications.PushNotificationDestinations d ON d.DestinationId = i.DestinationId WHERE i.ContentSourceType = N'new ticket';";
        await Eventually.UntilAsync(async () => (await SeedDatabase.LinesAsync(api, Broadcast)).Count > 0, TimeSpan.FromSeconds(30), TimeSpan.FromMilliseconds(200));
        await Eventually.UntilAsync(async () => (await SeedDatabase.LinesAsync(api, Broadcast)).Count > 1, TimeSpan.FromSeconds(2), TimeSpan.FromMilliseconds(200)); // a broadcast more, if one comes

        (await SeedDatabase.LinesAsync(api, Broadcast)).ShouldBe(["helpdesk@example.com"]);
    }

    private static async Task SaveAsync(HttpClient client, int broadcastMode, string? address, string? displayName)
    {
        using var response = await client.PostAsJsonAsync("/api/admin/push-notification-settings", new NotificationSettingsForm
        {
            IsEnabled = true,
            IsBackgroundQueueEnabled = true,
            SiteRootUrl = string.Empty,
            DeliveryIntervalMinutes = 600,
            RetryAttempts = 5,
            RetryIntervalMinutes = 2,
            IsBroadcastEnabled = true,
            BroadcastMode = broadcastMode,
            SendToCustomEmailAddress = address,
            SendToCustomEmailDisplayName = displayName,
            ExcludeSubscriberEvents = true,
            IsConsolidationEnabled = true,
            InitialConsolidationDelayMinutes = 2,
            MaxConsolidationDelayMinutes = 10,
        });
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private static async Task<HttpClient> SignedInClientAsync(WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program> host)
    {
        using var anonymous = host.CreateClient();
        using var signIn = await anonymous.PostAsJsonAsync("/api/auth/sign-in", new SignIn { UserNameOrEmail = "admin@example.com", Password = "123456" });
        signIn.EnsureSuccessStatusCode();
        var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", (await signIn.Content.ReadFromJsonAsync<SessionDto>())!.Token);
        return client;
    }

    /// <summary>A comment by the administrator on Test Ticket A, then time for the background work; the host stopped afterwards.</summary>
    private async Task CommentAsync(WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program> host)
    {
        await using (host)
        {
            using var anonymous = host.CreateClient();
            using var signIn = await anonymous.PostAsJsonAsync("/api/auth/sign-in", new SignIn { UserNameOrEmail = "admin@example.com", Password = "123456" });
            signIn.EnsureSuccessStatusCode();
            using var client = host.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", (await signIn.Content.ReadFromJsonAsync<SessionDto>())!.Token);
            var id = (await SeedDatabase.LinesAsync(api, "SELECT CONVERT(nvarchar(10), TicketId) FROM dbo.Tickets WHERE Title = N'Test Ticket A';")).Single();
            const string ItemsOfTicketA = "SELECT CONVERT(nvarchar(10), COUNT(*)) FROM notifications.PushNotificationItems i JOIN dbo.Tickets t ON t.TicketId = i.ContentSourceId WHERE t.Title = N'Test Ticket A';";
            using var response = await client.PostAsJsonAsync($"/api/ticket/{id}/activity/AddComment", new TicketActivityValues("<p>Checked.</p>", null, null, false));
            response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
            // the background queueing: an item of the commented ticket queued, or ten seconds when none is to come
            await Eventually.UntilAsync(
                async () => (await SeedDatabase.LinesAsync(api, ItemsOfTicketA)).Single() != "0",
                TimeSpan.FromSeconds(10),
                TimeSpan.FromMilliseconds(200));
        }
    }
}
