using Deskizr.Test.Integration.Parity;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// Roadmap item P-021 on the API: a stop of the API while the notification queue still starts, on a real database. SQL Server's client then
/// answers the cancelled command with a database error, not with a cancellation, and a cancelled save comes back wrapped by EF Core. The stop
/// was asked for, so the queue logs no error for it.
/// </summary>
public sealed class TicketDeskNotificationQueueStopApiTests(ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskNotificationQueueStopApiTests> api)
    : IClassFixture<ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskNotificationQueueStopApiTests>>, IAsyncLifetime
{
    private static readonly TimeSpan s_limit = TimeSpan.FromSeconds(60);

    public async Task InitializeAsync()
    {
        await SeedDatabase.StartAsync(api, ("TicketDesk:DemoModeEnabled", "true"));
        await SeedDatabase.ExecuteAsync(api, NotificationQueueParityFixture.NotificationSettingsSql);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    /// <summary>
    /// The start held in the database by a lock on the table it reads (an exclusive one) or writes (a shared one, which lets the read through),
    /// then the API stopped.
    /// </summary>
    [Theory]
    [Trait("Item", "P-021")]
    [InlineData("TABLOCKX, HOLDLOCK")]
    [InlineData("TABLOCK, HOLDLOCK")]
    public async Task A_start_cut_off_by_the_stop_is_not_logged_as_an_error(string lockHint)
    {
        await using var holder = new SqlConnection(api.ConnectionString);
        await holder.OpenAsync();
        await using var transaction = (SqlTransaction)await holder.BeginTransactionAsync();
        await using var hold = new SqlCommand($"SELECT COUNT(*) FROM notifications.SubscriberPushNotificationSettings WITH ({lockHint});", holder, transaction);
        await hold.ExecuteScalarAsync();
        await using var waiting = new SqlCommand("SELECT COUNT(*) FROM sys.dm_exec_requests WHERE blocking_session_id = @@SPID;", holder, transaction);
        using var log = new CollectingLog(LogLevel.Error);

        var heldUp = false;
        await using (var host = api.WithWebHostBuilder(builder => builder.ConfigureServices(services => services.AddSingleton<ILoggerProvider>(log))))
        {
            _ = host.Server;
            heldUp = await Eventually.UntilAsync(async () => (int)(await waiting.ExecuteScalarAsync())! > 0, s_limit);
        }

        heldUp.ShouldBeTrue("the queue's start never waited for the lock, so the stop cut nothing off");
        // The queue's own lines: the search index, which starts beside it, is not what this test is about.
        log.Lines.Where(line => line.Contains("notification queue", StringComparison.Ordinal)).ShouldBeEmpty();
    }
}
