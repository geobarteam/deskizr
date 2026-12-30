using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Deskizr.Contracts.Tickets;
using Deskizr.Contracts.Users;
using Deskizr.Test.Integration.Parity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// Roadmap item P-021 on the API, through its real entry point and container on a real database the demo data was seeded into: the
/// notification queue filled in the background after each save (<c>App_Start/Startup.PushNotifications.cs:38-257</c>,
/// <c>TdPushNotificationContext.cs:101-157</c>), with notifications on and demo mode off as <see cref="NotificationQueueParityFixture"/> starts
/// both applications. The in-process twin of <see cref="NotificationQueueParityTests"/>, for the mutation check; the clock stands still.
/// </summary>
public sealed class TicketDeskNotificationQueueApiTests(ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskNotificationQueueApiTests> api)
    : IClassFixture<ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskNotificationQueueApiTests>>, IAsyncLifetime
{
    private const string Staff = "staff@example.com";
    private const string Admin = "admin@example.com";
    private const string RegularUserId = "17f78f38-fa68-445f-90de-38896140db28";
    private const string AdminUserId = "64165817-9cb5-472f-8bfb-6a35ca54be6a";
    private const string TitlePrefix = "P021 ";

    private WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program>? _host;

    private WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program> Host => _host!;

    public async Task InitializeAsync()
    {
        await SeedDatabase.StartAsync(api, ("TicketDesk:DemoModeEnabled", "true")); // The demo data: the tickets and the demo users.
        await SeedDatabase.ExecuteAsync(api, NotificationQueueParityFixture.NotificationSettingsSql);
        _host = api.WithWebHostBuilder(_ => { });
        _ = _host.Server;
    }

    public async Task DisposeAsync()
    {
        if (_host is not null)
        {
            await _host.DisposeAsync();
        }
    }

    [Fact]
    [Trait("Item", "P-021")]
    public async Task Comments_queue_consolidate_and_cancel_the_writer_s_own_event()
    {
        var id = await TicketIdAsync("Test Ticket A");
        await SeedDatabase.ExecuteAsync(api, $"INSERT INTO dbo.TicketSubscribers (TicketId, SubscriberId) SELECT {id}, Id FROM dbo.IdentityUsers WHERE UserName = N'{Staff}';");
        using var admin = await SignedInClientAsync(Admin);

        await CommentAsync(admin, id, "On my way.");
        await QueueShouldBeAsync(id,
            ["ticket staff@example.com Scheduled events 1 canceled 0 retries 0 after 2", "ticket user@example.com Disabled events 1 canceled 0 retries 0 after none"]);
        await CommentAsync(admin, id, "Ordered a part.");
        await QueueShouldBeAsync(id,
        [
            "ticket staff@example.com Scheduled events 2 canceled 0 retries 0 after 2", "ticket user@example.com Disabled events 1 canceled 0 retries 0 after none",
            "ticket user@example.com Disabled events 1 canceled 0 retries 0 after none",
        ]);
        using var staff = await SignedInClientAsync(Staff);
        await CommentAsync(staff, id, "The part is here.");

        await QueueShouldBeAsync(id,
        [
            "ticket admin@example.com Scheduled events 1 canceled 0 retries 0 after 2", "ticket staff@example.com Scheduled events 2 canceled 1 retries 0 after 2",
            "ticket user@example.com Disabled events 1 canceled 0 retries 0 after none", "ticket user@example.com Disabled events 1 canceled 0 retries 0 after none",
            "ticket user@example.com Disabled events 1 canceled 0 retries 0 after none",
        ]);
    }

    [Fact]
    [Trait("Item", "P-021")]
    public async Task A_new_ticket_is_broadcast_once_per_notification_of_its_create_event_and_its_mail_names_it()
    {
        using var staff = await SignedInClientAsync(Staff);
        using var created = await staff.PostAsJsonAsync("/api/ticket/new", new NewTicket
        {
            ProjectId = 1,
            Title = $"{TitlePrefix}Printer jams",
            TicketType = "Problem",
            Category = "Hardware",
            Details = "Since this morning",
            IsHtml = true,
            Owner = RegularUserId,
            AssignedTo = AdminUserId,
        });
        created.IsSuccessStatusCode.ShouldBeTrue();
        var id = await TicketIdAsync($"{TitlePrefix}Printer jams");

        await QueueShouldBeAsync(id,
        [
            "new ticket admin@example.com Scheduled events - canceled - retries 0 after 0", "new ticket admin@example.com Scheduled events - canceled - retries 0 after 0",
            "new ticket staff@example.com Scheduled events - canceled - retries 0 after 0", "new ticket staff@example.com Scheduled events - canceled - retries 0 after 0",
            "ticket admin@example.com Scheduled events 1 canceled 0 retries 0 after 2", "ticket user@example.com Disabled events 1 canceled 0 retries 0 after none",
        ]);
        var subject = $"Ticket #{id} : {TitlePrefix}Printer jams";
        (await SeedDatabase.LinesAsync(api, $"SELECT MessageContent FROM notifications.PushNotificationItems WHERE ContentSourceId = {id} AND ContentSourceType = N'ticket';"))
            .ShouldAllBe(content => content.StartsWith($$"""{"Subject":"{{subject}}","TicketId":{{id}},"ForNewTicket":false,"IsMultiProject":true,"Html":""", StringComparison.Ordinal));
        (await SeedDatabase.LinesAsync(api, $"SELECT MessageContent FROM notifications.PushNotificationItems WHERE ContentSourceId = {id} AND ContentSourceType = N'new ticket';"))
            .ShouldAllBe(content => content.StartsWith($$"""{"Subject":"[New] {{subject}}","TicketId":{{id}},"ForNewTicket":true,"IsMultiProject":true,"Html":""", StringComparison.Ordinal));
    }

    private static async Task CommentAsync(HttpClient client, int ticketId, string comment)
    {
        using var response = await client.PostAsJsonAsync($"/api/ticket/{ticketId}/activity/AddComment", new TicketActivityValues($"<p>{comment}</p>", null, null, false));
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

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
            TimeSpan.FromMilliseconds(200));
        queue.ShouldBe(expected);
    }

    private async Task<List<string>> QueueAsync(int ticketId)
    {
        await using var connection = new SqlConnection(api.ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(NotificationQueueParityTests.QueueSql, connection);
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
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en-US");
        return client;
    }
}
