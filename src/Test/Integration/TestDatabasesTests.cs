using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Shouldly;

namespace Deskizr.Test.Integration;

/// <summary>
/// The test databases are cleaned up: a class's databases are gone when it has finished, and the sweep at the start of a run drops
/// what a killed run left, and nothing else.
/// </summary>
public sealed class TestDatabasesTests
{
    /// <summary>
    /// A process id no process has (Windows gives multiples of four, Linux none this high), another one in each test process: two that
    /// run this class at once do not share a database.
    /// </summary>
    private static readonly int s_deadProcess = 2_000_000_001 + Environment.ProcessId;

    private static readonly DateTime s_created = new(2026, 12, 15, 0, 8, 28, DateTimeKind.Utc);

    [Theory]
    [InlineData("Deskizr_Test_TicketDeskAuthApiTests_p31544")]
    [InlineData("Deskizr_Test_TicketDeskNotificationQueueApiTests_mutation1_p31544")]
    [InlineData("Deskizr_Test_TicketDeskFirstRunSetupEmptyApiTests_p31544_OddName'")]
    [InlineData("Deskizr_Test_TicketDeskFirstRunSetupEmptyApiTests_p31544_Odd]Name'")]
    [InlineData("Deskizr_Test_TicketDeskFirstRunSetupEmptyApiTests_mutation2_p31544_Empty]Odd'Name")]
    public void A_test_database_whose_process_is_gone_is_left_behind(string name) =>
        TestDatabases.IsLeftBehind(new TestDatabase(name, s_created), _ => null).ShouldBeTrue();

    [Theory]
    [InlineData("Deskizr")]
    [InlineData("TicketDeskReference")]
    [InlineData("Deskizr_p31544")]
    [InlineData("Deskizr_Test_p31544")]
    [InlineData("Deskizr_Test_TicketDeskAuthApiTests")]
    [InlineData("Deskizr_Test_TicketDeskAuthApiTests_31544")]
    [InlineData("Deskizr_Test_TicketDeskAuthApiTests_p31544x")]
    [InlineData("Deskizr_Test_TicketDeskAuthApiTests_p31544_Backup")]
    [InlineData("Deskizr_Test_TicketDeskAuthApiTests_other_p31544")]
    [InlineData("Deskizr_Test_TicketDeskAuthApiTests_p99999999999")]
    [InlineData("Old_Deskizr_Test_TicketDeskAuthApiTests_p31544")]
    [InlineData("deskizr_test_TicketDeskAuthApiTests_p31544")]
    [InlineData("Deskizr_Test_TicketDeskAuthApiTests_p31544\n")]
    public void A_name_outside_the_pattern_is_never_left_behind(string name) =>
        TestDatabases.IsLeftBehind(new TestDatabase(name, s_created), _ => null).ShouldBeFalse();

    [Theory]
    [InlineData(-60, false)] // the process that made the database, still running
    [InlineData(0, false)]
    [InlineData(60, true)] // another process, given the same id later
    public void A_running_process_keeps_only_a_database_made_after_it_started(int startedSecondsAfterTheDatabase, bool leftBehind) =>
        TestDatabases.IsLeftBehind(
            new TestDatabase("Deskizr_Test_TicketDeskAuthApiTests_p31544", s_created),
            id => id == 31544 ? new RunningProcess(s_created.AddSeconds(startedSecondsAfterTheDatabase)) : null).ShouldBe(leftBehind);

    [Fact]
    public void A_running_process_whose_start_cannot_be_read_keeps_its_database() =>
        TestDatabases.IsLeftBehind(new TestDatabase("Deskizr_Test_TicketDeskAuthApiTests_p31544", s_created), _ => new RunningProcess(null)).ShouldBeFalse();

    [Fact]
    public async Task A_database_that_does_not_drop_is_logged_and_the_sweep_goes_on()
    {
        var drops = new Dictionary<string, Task<bool>>
        {
            ["Deskizr_Test_FirstTests_p1"] = Task.FromException<bool>(new InvalidOperationException("in use")),
            ["Deskizr_Test_SecondTests_p1"] = Task.FromResult(false),
            ["Deskizr_Test_ThirdTests_p1"] = Task.FromResult(true),
        };
        var log = new List<string>();

        await TestDatabases.SweepAsync(drops.Keys.Prepend("Deskizr").Select(name => new TestDatabase(name, s_created)), _ => null, database => drops[database.Name], log.Add);

        log.ShouldBe(["not dropped: Deskizr_Test_FirstTests_p1: in use", "already gone: Deskizr_Test_SecondTests_p1", "dropped: Deskizr_Test_ThirdTests_p1"]);
    }

    /// <summary>The sweep on the real server: a dead process's database with a quote in its name goes, this process's own stays.</summary>
    [Fact]
    public async Task The_sweep_drops_a_dead_processs_database_and_keeps_a_live_ones()
    {
        var dead = $"Deskizr_Test_SweptTests_p{s_deadProcess}_OddName'";
        var live = $"Deskizr_Test_SweptTests_p{Environment.ProcessId}";
        await CreateAsync(dead);
        await CreateAsync(live);

        await TestDatabases.SweepAsync();

        var left = await NamesAsync("Deskizr_Test_SweptTests_p");
        await ExecuteAsync($"DROP DATABASE IF EXISTS [{live}];");
        left.ShouldNotContain(dead);
        left.ShouldContain(live);
    }

    /// <summary>
    /// A finished class leaves neither its own database nor one the application made beside it under a name the test does not know: a
    /// mutant of the setup's escaping turned <c>_Odd]Name'</c> into <c>_OddName'</c>, which no clean-up named (four left on 2026-12-16).
    /// </summary>
    [Fact]
    public async Task A_finished_class_leaves_no_database()
    {
        var api = new ApiFixture<Host.TicketDesk.Api.Program, FinishedTests>();
        await api.InitializeAsync();
        var name = new SqlConnectionStringBuilder(api.ConnectionString).InitialCatalog;
        await CreateAsync(name + "_OddName'");

        await ((IAsyncLifetime)api).DisposeAsync();

        (await NamesAsync(name)).ShouldBeEmpty();
    }

    /// <summary>A host that fails to stop still fails the class, but its database is dropped first.</summary>
    [Fact]
    public async Task A_class_whose_host_fails_to_stop_leaves_no_database()
    {
        var api = new ApiFixture<Host.TicketDesk.Api.Program, UnstoppableTests>();
        await api.InitializeAsync();
        var name = new SqlConnectionStringBuilder(api.ConnectionString).InitialCatalog;
        _ = api.WithWebHostBuilder(builder => builder.ConfigureTestServices(services => services.AddSingleton<IHostedService, FailsToStop>())).Server;

        var failure = await Record.ExceptionAsync(((IAsyncLifetime)api).DisposeAsync);

        (await NamesAsync(name)).ShouldBeEmpty();
        failure.ShouldNotBeNull().ToString().ShouldContain(FailsToStop.Message);
    }

    private static Task CreateAsync(string name) => ExecuteAsync($"CREATE DATABASE [{name}];");

    private static async Task ExecuteAsync(string sql)
    {
        await using var connection = new SqlConnection(TestDatabases.MasterConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<List<string>> NamesAsync(string start)
    {
        await using var connection = new SqlConnection(TestDatabases.MasterConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT name FROM sys.databases WHERE LEFT(name, LEN(@start)) = @start";
        command.Parameters.AddWithValue("@start", start);
        await using var reader = await command.ExecuteReaderAsync();
        var names = new List<string>();
        while (await reader.ReadAsync())
        {
            names.Add(reader.GetString(0));
        }

        return names;
    }

    /// <summary>Names the database of the fixture a test finishes.</summary>
    private sealed class FinishedTests;

    /// <summary>Names the database of the fixture whose host fails to stop.</summary>
    private sealed class UnstoppableTests;

    private sealed class FailsToStop : IHostedService
    {
        public const string Message = "this service does not stop";

        public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task StopAsync(CancellationToken cancellationToken) => throw new InvalidOperationException(Message);
    }
}
