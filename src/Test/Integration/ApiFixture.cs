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
    /// <summary>The test class's database (<see cref="TestDatabases.NameFor"/>).</summary>
    private static readonly string s_databaseName = TestDatabases.NameFor(typeof(TTestClass));

    public FakeClock Clock { get; } = new();

    public FakeMailSender Mail { get; } = new();

    /// <summary>The connection string of this test class's database, for a test that reads or seeds rows directly.</summary>
    public string ConnectionString => new SqlConnectionStringBuilder(TestDatabases.MasterConnectionString) { InitialCatalog = s_databaseName }.ConnectionString;

    /// <summary>
    /// Creates the database of this test class, empty, and runs every migration script on it; before the first one of the run, the sweep
    /// drops what earlier runs that were killed left behind.
    /// </summary>
    public async Task InitializeAsync()
    {
        await TestDatabases.SweepOnceAsync();
        await TestDatabases.DropAllOfAsync(s_databaseName);
        await TestDatabases.CreateAsync(s_databaseName);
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
    public Task DropDatabaseAsync() => TestDatabases.DropAllOfAsync(s_databaseName);

    /// <summary>
    /// Drops the databases of this test class when the class ends, also when a host does not stop well; a test process that is killed
    /// leaves them to the sweep of the next run.
    /// </summary>
    async Task IAsyncLifetime.DisposeAsync()
    {
        try
        {
            await DisposeAsync();
        }
        finally
        {
            await TestDatabases.DropAllOfAsync(s_databaseName);
        }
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
}
