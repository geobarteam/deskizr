using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Deskizr.Application.Tickets.Infrastructure;
using Deskizr.Contracts.Tickets;
using Deskizr.Contracts.Users;
using Deskizr.Test.Integration.Parity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using MimeKit;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// Roadmap item P-022 on the API, through its real entry point and container on a real database the demo data was seeded into: the ticket
/// e-mail rendered when it is queued and delivered through SMTP by the API's hosted service at its next round, to a local SMTP sink of its
/// own, with the settings of <see cref="NotificationDeliveryParityFixture"/>. The in-process twin of <see cref="NotificationDeliveryParityTests"/>;
/// the clock stands still, so the ticket's dates are the clock's.
/// </summary>
public sealed class TicketDeskNotificationDeliveryApiTests(ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskNotificationDeliveryApiTests> api)
    : IClassFixture<ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskNotificationDeliveryApiTests>>, IAsyncLifetime, IAsyncDisposable
{
    private const int SinkPort = 2527;
    private const string Staff = "staff@example.com";
    private const string RegularUserId = "17f78f38-fa68-445f-90de-38896140db28";
    private const string AdminUserId = "64165817-9cb5-472f-8bfb-6a35ca54be6a";
    private const string Title = "P022 Printer jams";

    private readonly SmtpSink _sink = new(SinkPort);
    private WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program>? _host;

    public async Task InitializeAsync()
    {
        await SeedDatabase.StartAsync(api, ("TicketDesk:DemoModeEnabled", "true")); // The demo data: the tickets and the demo users.
        await SeedDatabase.ExecuteAsync(api, NotificationDeliveryParityFixture.DeliverySettingsSql.Replace("\"SmtpPort\":2526", $"\"SmtpPort\":{SinkPort}", StringComparison.Ordinal));
        _host = api.WithWebHostBuilder(_ => { });
        _ = _host.Server;
    }

    public async Task DisposeAsync()
    {
        if (_host is not null)
        {
            await _host.DisposeAsync();
        }

        await _sink.DisposeAsync();
    }

    ValueTask IAsyncDisposable.DisposeAsync() => _sink.DisposeAsync();

    [Fact]
    [Trait("Item", "P-022")]
    public async Task A_new_ticket_s_mail_is_rendered_and_sent_through_smtp_at_the_next_round()
    {
        using var staff = await SignedInClientAsync(Staff);
        using var created = await staff.PostAsJsonAsync("/api/ticket/new", new NewTicket
        {
            ProjectId = 1,
            Title = Title,
            TicketType = "Problem",
            Category = "Hardware",
            Details = "Since this morning",
            IsHtml = true,
            Owner = RegularUserId,
            AssignedTo = AdminUserId,
        });
        created.IsSuccessStatusCode.ShouldBeTrue();
        var id = int.Parse((await SeedDatabase.LinesAsync(api, $"SELECT CONVERT(nvarchar(10), TicketId) FROM dbo.Tickets WHERE Title = N'{Title}';")).Single(), CultureInfo.InvariantCulture);
        var subject = $"Ticket #{id} : {Title}";
        await RoundNowAsync(id);

        var mails = await MailsAsync(5);

        mails.Select(mail => $"{mail.To.Single()} from {mail.From.Single()}: {mail.Subject}").Order(StringComparer.Ordinal).ShouldBe(
        [
            $"\"Admin User\" <admin@example.com> from \"TicketDesk\" <helpdesk@example.com>: {subject}",
            $"\"Admin User\" <admin@example.com> from \"TicketDesk\" <helpdesk@example.com>: [New] {subject}",
            $"\"Admin User\" <admin@example.com> from \"TicketDesk\" <helpdesk@example.com>: [New] {subject}",
            $"\"HelpDesk User\" <staff@example.com> from \"TicketDesk\" <helpdesk@example.com>: [New] {subject}",
            $"\"HelpDesk User\" <staff@example.com> from \"TicketDesk\" <helpdesk@example.com>: [New] {subject}",
        ]);
        (await DeliveredQueueAsync(id)).ShouldBe(
        [
            "new ticket admin@example.com Sent retries 0 send none", "new ticket admin@example.com Sent retries 0 send none",
            "new ticket staff@example.com Sent retries 0 send none", "new ticket staff@example.com Sent retries 0 send none",
            "ticket admin@example.com Sent retries 0 send none", "ticket user@example.com Disabled retries 0 send none",
        ]);

        var mail = mails.First(found => !(found.Subject ?? string.Empty).StartsWith('['));
        var saved = api.Clock.Now.DateTime;
        var longDate = saved.ToString("D", CultureInfo.CurrentCulture);
        var shortDate = saved.ToString("d", CultureInfo.CurrentCulture);
        Lines(mail.TextBody ?? string.Empty).ShouldBe(
        [
            "----------------------------------------------------------------",
            $"Ticket #{id} -  Hardware Problem",
            Title,
            "----------------------------------------------------------------",
            "Status: Active",
            "Assigned To: Admin User",
            "Owner: Regular User",
            $"Updated by: HelpDesk User at {shortDate} <time>",
            "Details",
            "Since this morning",
            "----------------------------------------------------------------",
            "Activity",
            "----------------------------------------------------------------",
            "HelpDesk User created the ticket on behalf of Regular User",
            $"{longDate} <time>",
            "----------------------------------------------------------------",
        ]);
        var html = mail.HtmlBody ?? string.Empty;
        Regex.Matches(html, "href=\"([^\"]*)\"").Select(match => match.Groups[1].Value).ShouldBe([$"/ticket/{id}", $"/ticket/{id}", $"/ticket/{id}"]);
        Lines(Regex.Replace(html[html.IndexOf("<body>", StringComparison.Ordinal)..], "<[^>]+>", "\n")).ShouldBe(
        [
            "Active", $"#{id}", Title, "Hardware Problem", "Project: Default", "Assigned To: Admin User", "Owner: Regular User",
            $"Updated by: HelpDesk User at {shortDate} <time>", "Since this morning", "Activity", "HelpDesk User",
            "created the ticket on behalf of Regular User", longDate, "<time>",
        ]);
    }

    private static List<string> Lines(string body) =>
    [
        .. body.Split('\n')
            .Select(line => System.Net.WebUtility.HtmlDecode(line).Trim())
            .Where(line => line.Length > 0)
            .Select(line => Regex.Replace(line, @"\b\d{1,2}:\d{2}( [AP]M)?", "<time>")),
    ];

    /// <summary>
    /// Once the ticket's six items are queued, the settings signal starts a delivery round at once, as a save of the settings does, so the
    /// test does not wait on the interval's wall-clock tick (which made it fail at random under the mutation run's load).
    /// </summary>
    private async Task RoundNowAsync(int ticketId)
    {
        var deadline = DateTime.UtcNow.AddSeconds(60);
        while ((await QueueAsync(ticketId)).Count < 6 && DateTime.UtcNow < deadline)
        {
            await Task.Delay(200);
        }

        _host!.Services.GetRequiredService<NotificationSettingsSignal>().Raise();
    }

    /// <summary>The ticket's queue once no item of it is still scheduled (each mail sent is marked a moment after the sink has it), or after 30 seconds.</summary>
    private async Task<List<string>> DeliveredQueueAsync(int ticketId)
    {
        var deadline = DateTime.UtcNow.AddSeconds(30);
        var queue = await QueueAsync(ticketId);
        while (queue.Exists(line => line.Contains(" Scheduled ", StringComparison.Ordinal)) && DateTime.UtcNow < deadline)
        {
            await Task.Delay(200);
            queue = await QueueAsync(ticketId);
        }

        return queue;
    }

    /// <summary>The mail of the round: waited for until the count is there, or for 150 seconds.</summary>
    private async Task<List<MimeMessage>> MailsAsync(int count)
    {
        var deadline = DateTime.UtcNow.AddSeconds(150);
        while (_sink.Messages.Count < count && DateTime.UtcNow < deadline)
        {
            await Task.Delay(500);
        }

        await Task.Delay(2000); // none more than expected
        return [.. _sink.Messages];
    }

    private async Task<List<string>> QueueAsync(int ticketId)
    {
        await using var connection = new SqlConnection(api.ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(NotificationDeliveryParityTests.DeliveredSql, connection);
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

    private async Task<HttpClient> SignedInClientAsync(string userName)
    {
        using var anonymous = _host!.CreateClient();
        using var signIn = await anonymous.PostAsJsonAsync("/api/auth/sign-in", new SignIn { UserNameOrEmail = userName, Password = "123456" });
        signIn.EnsureSuccessStatusCode();
        var client = _host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", (await signIn.Content.ReadFromJsonAsync<SessionDto>())!.Token);
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en-US");
        return client;
    }
}
