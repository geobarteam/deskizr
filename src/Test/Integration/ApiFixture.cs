using Deskizr.Application.Shared.Domain;
using Deskizr.Migrations;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Deskizr.Test.Integration;

public sealed class ApiFixture<TEntryPoint, TTestClass> : WebApplicationFactory<TEntryPoint>, IAsyncLifetime
    where TEntryPoint : class
    where TTestClass : class
{
    /// <summary>The environment variable that names the SQL Server of the tests; without it the local instance `.` is used.</summary>
    private const string ServerVariable = "TEST_SQLSERVER";

    /// <summary>
    /// The environment variable that names a lane of runs side by side (the mutation check's parallel Stryker runs): its letters
    /// and digits end the database's name, so two lanes running the same test class never share, nor drop, one database.
    /// </summary>
    private const string LaneVariable = "TEST_DATABASE_LANE";

    /// <summary>
    /// The test class's database, ended by the test process's id: Stryker.NET runs mutants side by side in test processes of their own,
    /// each running the same test classes, and with one name per class each process dropped and re-created the database under the others'
    /// running tests, so tests failed at random and mutants that no test can kill were reported killed (P-020's mutation evidence).
    /// </summary>
    private static readonly string s_databaseName =
        $"Deskizr_Test_{Clean(typeof(TTestClass).Name)}{(Environment.GetEnvironmentVariable(LaneVariable) is { Length: > 0 } lane ? $"_{Clean(lane)}" : string.Empty)}_p{Environment.ProcessId}";

    public FakeClock Clock { get; } = new();

    public FakeMailSender Mail { get; } = new();

    /// <summary>The connection string of this test class's database, for a test that reads or seeds rows directly.</summary>
    public string ConnectionString => new SqlConnectionStringBuilder(MasterConnectionString) { InitialCatalog = s_databaseName }.ConnectionString;

    private static string SqlServer => Environment.GetEnvironmentVariable(ServerVariable) is { Length: > 0 } server ? server : ".";

    private static string MasterConnectionString => new SqlConnectionStringBuilder
    {
        DataSource = SqlServer,
        InitialCatalog = "master",
        IntegratedSecurity = true,
        TrustServerCertificate = true,
    }.ConnectionString;

    /// <summary>Creates the database of this test class, empty, and runs every migration script on it.</summary>
    public async Task InitializeAsync()
    {
        await DropAsync();
        await ExecuteOnMasterAsync($"CREATE DATABASE [{s_databaseName}];");
        var result = MigrationRunner.Run(ConnectionString);
        if (!result.Successful)
        {
            throw new InvalidOperationException($"The migration scripts failed on {s_databaseName} at {result.ErrorScript?.Name}.", result.Error);
        }
    }

    /// <summary>
    /// Drops the database of this test class, for a test of the first-run setup (roadmap item P-024), whose first state is no database:
    /// call it before the host starts.
    /// </summary>
    public async Task DropDatabaseAsync()
    {
        SqlConnection.ClearAllPools();
        await DropAsync();
    }

    /// <summary>Drops the database of this test class when the class ends (a test process that is killed leaves its database behind).</summary>
    async Task IAsyncLifetime.DisposeAsync()
    {
        await DisposeAsync();
        SqlConnection.ClearAllPools();
        await DropAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Database", ConnectionString);

        // A search index of its own for every host the tests start (P-016): a Lucene index has one writer, and test classes run side by side.
        builder.UseSetting("TicketDesk:SearchIndexPath", Path.Combine(Path.GetTempPath(), "Deskizr_Test_SearchIndex", Guid.NewGuid().ToString("N")));
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IClock>();
            services.AddSingleton<IClock>(Clock);
            services.RemoveAll<IMailSender>();
            services.AddSingleton<IMailSender>(Mail);
        });
    }

    /// <summary>
    /// Drops the database of this test class when it exists: a plain DROP first, so a database whose files are gone (ALTER
    /// fails on it with Msg 5120) still drops; single-user mode, which rolls open connections back, only when that fails.
    /// </summary>
    private static async Task DropAsync()
    {
        try
        {
            await ExecuteOnMasterAsync($"IF DB_ID(N'{s_databaseName}') IS NOT NULL DROP DATABASE [{s_databaseName}];");
        }
        catch (SqlException)
        {
            await ExecuteOnMasterAsync(
                $"IF DB_ID(N'{s_databaseName}') IS NOT NULL BEGIN ALTER DATABASE [{s_databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{s_databaseName}]; END;");
        }
    }

    private static string Clean(string name) => new(name.Where(c => char.IsLetterOrDigit(c) || c == '_').ToArray());

    private static async Task ExecuteOnMasterAsync(string sql)
    {
        await using var connection = new SqlConnection(MasterConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }
}

/// <summary>The clock of the tests: it stands still until a test moves it.</summary>
public sealed class FakeClock : IClock
{
    public DateTimeOffset Now { get; set; } = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    public void Advance(TimeSpan by) => Now += by;
}

/// <summary>The mail sender of the tests: it sends nothing and keeps what was sent.</summary>
public sealed class FakeMailSender : IMailSender
{
    private readonly List<Mail> _sent = [];

    public IReadOnlyList<Mail> Sent => _sent;

    public Task SendAsync(Mail mail, CancellationToken cancellationToken)
    {
        _sent.Add(mail);
        return Task.CompletedTask;
    }
}
