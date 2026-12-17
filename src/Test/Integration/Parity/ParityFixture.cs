using System.Collections.Concurrent;
using System.Diagnostics;
using Microsoft.Playwright;

namespace Deskizr.Test.Integration.Parity;

/// <summary>The application a parity test runs against.</summary>
public enum ParityApplication
{
    /// <summary>The port: the API and the client of this solution, started by <c>_tools/port.mjs</c> (the item gate).</summary>
    Port,

    /// <summary>The original, TicketDesk 2.5, started from its disposable copy by the reference run's scripts (the reference gate).</summary>
    Original,
}

/// <summary>
/// The parity harness (roadmap item P-000, roadmap Q-3): one application in its first state and a headless browser on it, shared
/// by every parity test of the run. The environment variable <c>PARITY_TARGET</c> names the application: <c>original</c> for the
/// reference gate, anything else or nothing for the port. The original is reset to its demo data and started by the reference
/// run's Reset and Start (<c>_port/reference/</c>, roadmap Q-4) and stopped by its Stop; the port by <c>_tools/port.mjs</c>.
/// Both are stopped when the run ends, whatever its result.
/// </summary>
public class ParityFixture : IAsyncLifetime
{
    /// <summary>
    /// True when the application is started with self-registration on (roadmap item P-006): the reference run's Start and the port's
    /// start with <c>--register</c>. Off, as both applications are configured, for every other parity test.
    /// </summary>
    protected virtual bool RegisterEnabled => false;

    /// <summary>
    /// False when the application runs out of demo mode (roadmap item P-015, uploads): both are seeded with the demo data first, the
    /// original by its Reset <c>--demo</c> and the port by a start in demo mode, then started with demo mode off, the original's Start
    /// <c>--no-demo</c>; the demo data stays, as it does on the original when its setting changes.
    /// </summary>
    protected virtual bool DemoMode => true;

    /// <summary>
    /// SQL run on the application's database after the demo data is seeded and before the application starts for the tests (roadmap
    /// item P-021): settings the original reads only at start, the same SQL on both. None by default.
    /// </summary>
    protected virtual string? BeforeStartSql => null;

    /// <summary>
    /// True when the application starts on the empty database (roadmap item P-024, roadmap Q-4): the original by its Reset without
    /// <c>--demo</c>, which drops its database and leaves the copy's Web.config as committed (setup enabled); the port by its reset
    /// <c>--empty</c>, which drops its database, and a start out of demo mode. Both then show their first-run setup.
    /// </summary>
    protected virtual bool EmptyDatabase => false;

    /// <summary>The environment variable that names the application of the run.</summary>
    public const string TargetVariable = "PARITY_TARGET";

    private static readonly TimeSpan ScriptTimeout = TimeSpan.FromMinutes(15);

    private readonly ConcurrentBag<IBrowserContext> contexts = [];
    private IPlaywright? playwright;
    private IBrowser? browser;
    private bool startRequested;
    private bool stopped;

    /// <summary>The application of this run.</summary>
    public ParityApplication Application { get; } =
        string.Equals(Environment.GetEnvironmentVariable(TargetVariable), "original", StringComparison.OrdinalIgnoreCase)
            ? ParityApplication.Original
            : ParityApplication.Port;

    /// <summary>Where the application answers in the browser.</summary>
    public Uri BaseUrl => Application == ParityApplication.Original ? new Uri("http://localhost:44771/") : new Uri("https://localhost:7070/");

    /// <summary>
    /// The database of the application of this run, for a parity test that reads what the application wrote with the same SQL on
    /// both (roadmap item P-003): the original's <c>TicketDeskReference</c> on the reference run's SQL Server
    /// (<c>REFERENCE_SQLSERVER</c>, else <c>localhost</c>), the port's <c>Deskizr</c> on the tests' (<c>TEST_SQLSERVER</c>, else
    /// <c>.</c>), as <c>_port/reference/env.mjs</c> and <c>_tools/port.mjs</c> name them; Windows sign-in, no secret.
    /// </summary>
    public string DatabaseConnectionString => new Microsoft.Data.SqlClient.SqlConnectionStringBuilder
    {
        DataSource = Application == ParityApplication.Original
            ? Environment.GetEnvironmentVariable("REFERENCE_SQLSERVER") is { Length: > 0 } reference ? reference : "localhost"
            : Environment.GetEnvironmentVariable("TEST_SQLSERVER") is { Length: > 0 } test ? test : ".",
        InitialCatalog = Application == ParityApplication.Original ? "TicketDeskReference" : "Deskizr",
        IntegratedSecurity = true,
        TrustServerCertificate = true,
    }.ConnectionString;

    /// <summary>
    /// The folder of a ticket's attached files (roadmap item P-010): the original's file store under the disposable copy's
    /// <c>App_Data/filestore</c> (<c>TicketDesk.IO/FileStorage/TicketDeskFileStorage.cs:39, 138-142</c>), in the Pack value Reference run
    /// folder; the port's under <c>artifacts/port-run/filestore</c>, where <c>_tools/port.mjs</c> starts the API's file store.
    /// </summary>
    public string AttachmentFolder(int ticketId) =>
        Path.Combine(FileStore(), "ticketdesk-attachments", ticketId.ToString(System.Globalization.CultureInfo.InvariantCulture));

    /// <summary>
    /// The folder of the pending uploads (roadmap item P-015): <c>ticketdesk-attachments/pending</c>, each file named
    /// <c>&lt;name&gt;.&lt;temporary id&gt;</c> (<c>TicketDeskFileStorage.cs:123-142</c>), on both.
    /// </summary>
    public string PendingFolder() => Path.Combine(FileStore(), "ticketdesk-attachments", "pending");

    /// <summary>
    /// Where a JSON or file request of the original goes on the application of the run (roadmap Q-3, item P-015): the original's
    /// <c>/file/&lt;path&gt;</c> under its address, the API's <c>/api/file/&lt;path&gt;</c> under the port's API (DEV-27).
    /// </summary>
    public Uri FileEndpoint(string path) =>
        Application == ParityApplication.Original ? new Uri(BaseUrl, $"file/{path}") : new Uri($"https://localhost:7028/api/file/{path}");

    private string FileStore() =>
        Application == ParityApplication.Original
            ? Path.Combine(ReferenceRunFolder(), "TicketDesk", "TicketDesk.Web.Client", "App_Data", "filestore")
            : Path.Combine(ProjectRoot(), "artifacts", "port-run", "filestore");

    /// <summary>The selectors of the application of this run.</summary>
    public ParitySelectors Selectors => ParitySelectors.For(Application);

    public async Task InitializeAsync()
    {
        try
        {
            // The original's Reset stops what its Start began before; the port's start refuses to start when something already
            // answers on its addresses, so a run never tests an application it did not start. A start that fails halfway is
            // stopped below.
            if (EmptyDatabase)
            {
                await RunNodeAsync(Application == ParityApplication.Original ? "_port/reference/reset.mjs" : "_tools/port.mjs", Application == ParityApplication.Original ? [] : ["reset", "--empty"]);
                startRequested = true;
                await RunNodeAsync(Application == ParityApplication.Original ? "_port/reference/start.mjs" : "_tools/port.mjs", Application == ParityApplication.Original ? [] : ["start"]);
            }
            else if (Application == ParityApplication.Original)
            {
                await RunNodeAsync("_port/reference/reset.mjs", "--demo");
                string[] startArguments = [.. RegisterEnabled ? ["--register"] : Array.Empty<string>(), .. DemoMode ? Array.Empty<string>() : ["--no-demo"]];
                startRequested = true;
                if (BeforeStartSql is not null)
                {
                    // The original creates its notifications schema, and its default notification settings, at its first start out of
                    // demo mode (Startup.PushNotifications.cs:49-57, TdPushNotificationContext.cs:69-89): started once and stopped first.
                    await RunNodeAsync("_port/reference/start.mjs", startArguments);
                    await RunNodeAsync("_port/reference/stop.mjs");
                    await RunBeforeStartSqlAsync();
                }

                await RunNodeAsync("_port/reference/start.mjs", startArguments);
            }
            else
            {
                await RunNodeAsync("_tools/port.mjs", "reset");
                startRequested = true;
                await RunNodeAsync("_tools/port.mjs", RegisterEnabled ? ["start", "--demo", "--register"] : ["start", "--demo"]);
                if (!DemoMode)
                {
                    await RunNodeAsync("_tools/port.mjs", "stop");
                    await RunBeforeStartSqlAsync();
                    await RunNodeAsync("_tools/port.mjs", "start");
                }
            }

            var installed = Microsoft.Playwright.Program.Main(["install", "chromium"]);
            if (installed != 0)
            {
                throw new InvalidOperationException($"playwright install chromium ended with {installed}");
            }

            playwright = await Playwright.CreateAsync();
            browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });
            Assertions.SetDefaultExpectTimeout(30_000);
        }
        catch (Exception startError)
        {
            try
            {
                await StopAsync();
            }
            catch (Exception stopError)
            {
                throw new AggregateException("The parity fixture's start failed, and so did the Stop after it.", startError, stopError);
            }

            throw;
        }
    }

    public async Task DisposeAsync()
    {
        try
        {
            foreach (var context in contexts)
            {
                await context.DisposeAsync();
            }

            if (browser is not null)
            {
                await browser.DisposeAsync();
            }

            playwright?.Dispose();
        }
        finally
        {
            await StopAsync();
        }
    }

    /// <summary>
    /// A page of a new browser context: no cookie, no storage, an anonymous visitor; relative URLs go to <see cref="BaseUrl"/>.
    /// The port's development certificate is accepted; the context is disposed when the run ends.
    /// </summary>
    public async Task<IPage> NewPageAsync()
    {
        var context = await (browser ?? throw new InvalidOperationException("The parity fixture is not initialized."))
            .NewContextAsync(new BrowserNewContextOptions { BaseURL = BaseUrl.ToString(), IgnoreHTTPSErrors = true });
        contexts.Add(context);
        return await context.NewPageAsync();
    }

    /// <summary>Stops what this fixture started, once; a start that failed halfway is stopped too.</summary>
    private async Task StopAsync()
    {
        if (!startRequested || stopped)
        {
            return;
        }

        stopped = true;
        if (Application == ParityApplication.Original)
        {
            await RunNodeAsync("_port/reference/stop.mjs");
        }
        else
        {
            await RunNodeAsync("_tools/port.mjs", "stop");
        }
    }

    private async Task RunBeforeStartSqlAsync()
    {
        if (BeforeStartSql is not { } sql)
        {
            return;
        }

        await using var connection = new Microsoft.Data.SqlClient.SqlConnection(DatabaseConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }

    private static async Task RunNodeAsync(string script, params string[] arguments)
    {
        var start = new ProcessStartInfo("node")
        {
            WorkingDirectory = ProjectRoot(),
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        start.ArgumentList.Add(script);
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start) ?? throw new InvalidOperationException($"node {script} did not start");
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(ScriptTimeout);
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException($"node {script} {string.Join(' ', arguments)} did not end within {ScriptTimeout.TotalMinutes} minutes and was killed:\n{await output}\n{await error}");
        }

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"node {script} {string.Join(' ', arguments)} ended with {process.ExitCode}:\n{await output}\n{await error}");
        }
    }

    /// <summary>The Pack value Reference run folder of CLAUDE.md, as <c>_port/reference/env.mjs</c> reads it.</summary>
    private static string ReferenceRunFolder()
    {
        const string label = "- **Reference run folder**: `";
        var line = File.ReadLines(Path.Combine(ProjectRoot(), "CLAUDE.md")).FirstOrDefault(entry => entry.StartsWith(label, StringComparison.Ordinal))
            ?? throw new InvalidOperationException("CLAUDE.md has no Pack value Reference run folder");
        return line[label.Length..line.IndexOf('`', label.Length)];
    }

    /// <summary>The project's root: the first folder above the test's output that holds CLAUDE.md.</summary>
    private static string ProjectRoot()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, "CLAUDE.md")))
            {
                return folder.FullName;
            }
        }

        throw new InvalidOperationException($"No CLAUDE.md above {AppContext.BaseDirectory}");
    }
}

/// <summary>Every parity test that drives a browser shares one <see cref="ParityFixture"/>: one application started once per run.</summary>
[CollectionDefinition(Name)]
public sealed class ParityGroup : ICollectionFixture<ParityFixture>
{
    public const string Name = "Parity";
}

/// <summary>
/// Both applications with self-registration on (roadmap item P-006): the original's <c>ticketdesk:RegisterEnabled</c> and the port's
/// <c>TicketDesk:RegisterEnabled</c>, from their starts' <c>--register</c>.
/// </summary>
public sealed class RegistrationParityFixture : ParityFixture
{
    protected override bool RegisterEnabled => true;
}

/// <summary>
/// The parity tests that need registration on share one <see cref="RegistrationParityFixture"/>. The group runs alone, after the
/// <see cref="ParityGroup"/> stopped its application, since both start the same application on the same addresses.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class RegistrationParityGroup : ICollectionFixture<RegistrationParityFixture>
{
    public const string Name = "Parity with registration";
}

/// <summary>Both applications out of demo mode (roadmap item P-015): uploads accepted, on the demo data.</summary>
public sealed class UploadParityFixture : ParityFixture
{
    protected override bool DemoMode => false;
}

/// <summary>
/// The parity tests that need demo mode off share one <see cref="UploadParityFixture"/>; the group runs alone, as the registration
/// group does, since it starts the same application on the same addresses.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class UploadParityGroup : ICollectionFixture<UploadParityFixture>
{
    public const string Name = "Parity with uploads";
}

/// <summary>
/// Both applications on their demo data, of their own (roadmap item P-025): its tests remove all data and create the demo data again, so
/// they get a start of their own and leave no other group a changed database.
/// </summary>
public sealed class DemoDataParityFixture : ParityFixture;

/// <summary>
/// The parity tests of the demo data management share one <see cref="DemoDataParityFixture"/>; the group runs alone, as the registration
/// group does, since it starts the same application on the same addresses.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class DemoDataParityGroup : ICollectionFixture<DemoDataParityFixture>
{
    public const string Name = "Parity of the demo data management";
}

/// <summary>Both applications on the empty database (roadmap item P-024): their first-run setup.</summary>
public sealed class EmptyDatabaseParityFixture : ParityFixture
{
    protected override bool EmptyDatabase => true;
}

/// <summary>
/// The parity tests of the first-run setup share one <see cref="EmptyDatabaseParityFixture"/>; the group runs alone, as the registration
/// group does, since it starts the same application on the same addresses.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class EmptyDatabaseParityGroup : ICollectionFixture<EmptyDatabaseParityFixture>
{
    public const string Name = "Parity on the empty database";
}
