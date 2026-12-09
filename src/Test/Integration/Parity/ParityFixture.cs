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
public sealed class ParityFixture : IAsyncLifetime
{
    /// <summary>The environment variable that names the application of the run.</summary>
    public const string TargetVariable = "PARITY_TARGET";

    private static readonly TimeSpan ScriptTimeout = TimeSpan.FromMinutes(15);

    private IPlaywright? playwright;
    private IBrowser? browser;

    /// <summary>The application of this run.</summary>
    public ParityApplication Application { get; } =
        string.Equals(Environment.GetEnvironmentVariable(TargetVariable), "original", StringComparison.OrdinalIgnoreCase)
            ? ParityApplication.Original
            : ParityApplication.Port;

    /// <summary>Where the application answers in the browser.</summary>
    public Uri BaseUrl => Application == ParityApplication.Original ? new Uri("http://localhost:52771/") : new Uri("https://localhost:7070/");

    /// <summary>The selectors of the application of this run.</summary>
    public ParitySelectors Selectors => ParitySelectors.For(Application);

    public async Task InitializeAsync()
    {
        if (Application == ParityApplication.Original)
        {
            await RunNodeAsync("_port/reference/reset.mjs", "--demo");
            await RunNodeAsync("_port/reference/start.mjs");
        }
        else
        {
            await RunNodeAsync("_tools/port.mjs", "reset");
            await RunNodeAsync("_tools/port.mjs", "start");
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

    public async Task DisposeAsync()
    {
        if (browser is not null)
        {
            await browser.DisposeAsync();
        }

        playwright?.Dispose();
        if (Application == ParityApplication.Original)
        {
            await RunNodeAsync("_port/reference/stop.mjs");
        }
        else
        {
            await RunNodeAsync("_tools/port.mjs", "stop");
        }
    }

    /// <summary>A page of a new browser context: no cookie, no storage, an anonymous visitor; relative URLs go to <see cref="BaseUrl"/>.</summary>
    public async Task<IPage> NewPageAsync()
    {
        var context = await (browser ?? throw new InvalidOperationException("The parity fixture is not initialized."))
            .NewContextAsync(new BrowserNewContextOptions { BaseURL = BaseUrl.ToString() });
        return await context.NewPageAsync();
    }

    private static async Task RunNodeAsync(string script, params string[] arguments)
    {
        var start = new ProcessStartInfo("node")
        {
            WorkingDirectory = ProjectRoot(),
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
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
        await process.WaitForExitAsync(timeout.Token);
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"node {script} {string.Join(' ', arguments)} ended with {process.ExitCode}:\n{await output}\n{await error}");
        }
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
