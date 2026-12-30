using System.Text.Json;
using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;
using Deskizr.Test.Integration.Parity;
using Microsoft.Playwright;
using Shouldly;

namespace Deskizr.Test.Integration.DesignSystem;

/// <summary>
/// Design rule D-10: every page of <c>_docs/design-system/pages.json</c> with an address is opened in light and in dark (the stored mode
/// under <c>dv-mode</c>, set before the page loads), at 1440 and 390 pixels wide, scanned for WCAG 2.2 A and AA, and photographed under
/// <c>artifacts/design/</c>. A page not converted yet is skipped with its reason; the slice that converts it gives its address. From the
/// kit's template; on Deskizr only, under DEV-55, which replaced the original's look.
/// </summary>
[Collection(ParityGroup.Name)]
public sealed class DesignPagesTests(ParityFixture fixture)
{
    private const int Height = 900;

    private static readonly string[] s_modes = ["light", "dark"];
    private static readonly int[] s_widths = [1440, 390];
    private static readonly List<string> s_tags = ["wcag2a", "wcag2aa", "wcag21a", "wcag21aa", "wcag22aa"];

    [Fact]
    [Trait("AC", "AC-28")]
    public async Task Every_listed_page_passes_the_accessibility_scan_in_light_and_dark_and_is_photographed()
    {
        // Arrange
        var root = RepositoryRoot();
        using var pages = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(root, "_docs", "design-system", "pages.json")));
        var shots = Path.Combine(root, "artifacts", "design");
        Directory.CreateDirectory(shots);
        var failures = new List<string>();

        // Act
        foreach (var row in pages.RootElement.EnumerateArray().Where(row => !row.TryGetProperty("skip", out _)))
        {
            foreach (var mode in s_modes)
            {
                failures.AddRange(await LookAtAsync(row, mode, shots));
            }
        }

        // Assert
        failures.ShouldBeEmpty();
    }

    /// <summary>Opens one page in one mode, photographs it at each width and gives its violations.</summary>
    private async Task<List<string>> LookAtAsync(JsonElement row, string mode, string shots)
    {
        var address = row.GetProperty("address").GetString()!; // the design check refuses a row without an address or a skip
        var page = await fixture.NewPageAsync(new BrowserNewContextOptions { ViewportSize = new ViewportSize { Width = s_widths[0], Height = Height } });

        // The stored mode, set before the page loads, so the boot script applies it before the first paint.
        await page.Context.AddInitScriptAsync($"window.localStorage.setItem('dv-mode', '{mode}');");
        if (row.TryGetProperty("signIn", out var signIn) && signIn.GetBoolean())
        {
            await SignInAsync(page);
        }

        await page.GotoAsync(address);
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var failures = new List<string>();
        foreach (var width in s_widths)
        {
            await page.SetViewportSizeAsync(width, Height);
            await page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(shots, $"{ShotName(row.GetProperty("route").GetString()!)}-{mode}-{width}.png"), FullPage = true });
            var result = await page.RunAxe(new AxeRunOptions { RunOnly = new RunOnlyOptions { Type = "tag", Values = s_tags } });
            failures.AddRange(result.Violations.Select(violation =>
                $"{address} ({mode}, {width}): {violation.Id}: {violation.Help}: {string.Join(", ", violation.Nodes.Select(node => node.Target.ToString()))}"));
        }

        return failures;
    }

    /// <summary>Signs in as the demo administrator, who may open every page.</summary>
    private async Task SignInAsync(IPage page)
    {
        await page.GotoAsync("user/sign-in");
        await page.Locator(fixture.Selectors.SignInUserNameOrEmail).FillAsync("admin@example.com");
        await page.Locator(fixture.Selectors.SignInPassword).FillAsync("123456");
        await page.Locator(fixture.Selectors.SignInSubmit).ClickAsync();
        await Assertions.Expect(page).ToHaveURLAsync(fixture.BaseUrl.ToString());
    }

    private static string ShotName(string route)
    {
        var name = new string([.. route.Select(character => char.IsLetterOrDigit(character) ? character : '-')]).Trim('-');
        return name.Length == 0 ? "home" : name;
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, "_docs", "design-system")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("No _docs/design-system/ above the test's folder.");
    }
}
