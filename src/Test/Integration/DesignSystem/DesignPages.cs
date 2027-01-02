using System.Text.Json;
using System.Text.RegularExpressions;
using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;
using Deskizr.Test.Integration.Parity;
using Microsoft.Playwright;

namespace Deskizr.Test.Integration.DesignSystem;

/// <summary>
/// What the classes of the design pages test share, one class per start of Deskizr: the rows of <c>_docs/design-system/pages.json</c>, and
/// how a page is opened in a mode, scanned for WCAG 2.2 A and AA, photographed under <c>artifacts/design/</c> and judged by
/// <see cref="DesignPageRules"/>, at 1440 and 390 pixels wide.
/// </summary>
public sealed partial class DesignPages(ParityFixture fixture)
{
    private const int Height = 900;

    private const string PagesFolder = "src/Host/TicketDesk/Client";

    /// <summary>Reads <see cref="DesignPageFacts"/>; the theme's colours are painted on an element of their own, so they compare with the buttons'.</summary>
    private const string ReadFacts = """
        root => {
            const painted = token => {
                const probe = document.body.appendChild(document.createElement('div'));
                probe.style.backgroundColor = `var(${token})`;
                const colour = getComputedStyle(probe).backgroundColor;
                probe.remove();
                return colour;
            };
            const shown = (selector, from) => [...from.querySelectorAll(selector)].filter(element => element.checkVisibility({ visibilityProperty: true }));
            return JSON.stringify({
                address: location.pathname + location.search,
                windowWidth: window.innerWidth,
                documentWidth: document.documentElement.scrollWidth,
                mainHeadings: shown('h1, [role=heading][aria-level="1"]', document).map(heading => heading.innerText.trim()),
                primary: painted('--dv-color-primary'),
                errors: [painted('--dv-color-error'), painted('--dv-color-error-text')],
                buttons: shown('button, a, [role=button], input[type=submit], input[type=button]', root)
                    .filter(button => !button.closest('[data-dv-part=nav], [data-old-part]'))
                    .map(button => ({
                        name: (button.getAttribute('aria-label') || button.innerText || button.value || '').trim(),
                        background: getComputedStyle(button).backgroundColor,
                        text: getComputedStyle(button).color
                    }))
            });
        }
        """;

    /// <summary>
    /// What is still old inside a converted page, left out of the scan and of the count of the buttons: on the new ticket the tag picker until
    /// slice 10b of the spec, the upload area until slice 11 and the editors until slice 12, which each take their mark away.
    /// </summary>
    private static readonly AxeSelector s_oldParts = new("[data-old-part]");

    private static readonly AxeRunContext s_lightContext = new() { Exclude = [s_oldParts] };

    /// <summary>
    /// The text users wrote, left out of the dark scan until slice 21 of the spec gives it its light surface: it may hold colours of its own.
    /// </summary>
    private static readonly AxeRunContext s_darkContext = new() { Exclude = [s_oldParts, new AxeSelector("[data-written-text]")] };

    private static readonly string[] s_modes = ["light", "dark"];
    private static readonly int[] s_widths = [1440, 390];
    private static readonly List<string> s_tags = ["wcag2a", "wcag2aa", "wcag21a", "wcag21aa", "wcag22aa"];

    /// <summary>The rows opened in <paramref name="state"/>.</summary>
    public static IReadOnlyList<DesignPageRow> Opened(string state) => [.. Rows().Where(row => row.Skip is null && row.OpenedIn.Contains(state))];

    /// <summary>The faults of the list itself, against the client's pages and the list of old files.</summary>
    public static IReadOnlyList<string> ListFaults()
    {
        var root = RepositoryRoot();
        var pages = new Dictionary<string, (string, string)>();
        foreach (var file in Directory.EnumerateFiles(Path.Combine(root, PagesFolder), "*.razor", SearchOption.AllDirectories))
        {
            var markup = File.ReadAllText(file);
            foreach (Match page in PageDirective().Matches(markup))
            {
                pages[page.Groups["route"].Value] = (Path.GetRelativePath(root, file).Replace('\\', '/'), markup);
            }
        }

        var legacy = Path.Combine(root, "_docs", "design-system", "legacy.txt");
        return DesignPageRules.OfList(Rows(), pages, File.Exists(legacy) ? File.ReadAllLines(legacy) : []);
    }

    /// <summary>What the browser reads from the page; the buttons only from <paramref name="root"/>, such as an open dialog.</summary>
    public static async Task<DesignPageFacts> ReadAsync(IPage page, string root = "body") =>
        JsonSerializer.Deserialize<DesignPageFacts>(await page.Locator(root).EvaluateAsync<string>(ReadFacts), JsonSerializerOptions.Web)
        ?? throw new InvalidOperationException("The browser read nothing.");

    /// <summary>Opens every page of <paramref name="state"/>, and the pages only the test knows, in light and dark and gives every fault, with its page, mode and width.</summary>
    public async Task<IReadOnlyList<string>> FaultsAsync(string state, params DesignPageRow[] others)
    {
        var faults = new List<string>();
        foreach (var row in Opened(state).Concat(others))
        {
            foreach (var mode in s_modes)
            {
                faults.AddRange(await LookAtAsync(row, mode, state));
            }
        }

        return faults;
    }

    /// <summary>Opens the row's page, signed in when it asks for it, and waits until it stands.</summary>
    public async Task<IPage> OpenAsync(DesignPageRow row, string mode = "light", int width = 1440)
    {
        var page = await fixture.NewPageAsync(new BrowserNewContextOptions { ViewportSize = new ViewportSize { Width = width, Height = Height } });

        // The stored mode, set before the page loads, so the boot script applies it before the first paint.
        await page.Context.AddInitScriptAsync($"window.localStorage.setItem('dv-mode', '{mode}');");
        if (row.SignIn)
        {
            await SignInAsync(page);
        }

        await page.GotoAsync(AddressOf(row));
        await Assertions.Expect(page.Locator(".loading-progress")).ToHaveCountAsync(0);
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        return page;
    }

    private async Task<List<string>> LookAtAsync(DesignPageRow row, string mode, string state)
    {
        var shots = Path.Combine(RepositoryRoot(), "artifacts", "design");
        Directory.CreateDirectory(shots);

        var faults = new List<string>();
        foreach (var width in s_widths)
        {
            // Opened anew at each width: a window made narrow afterwards keeps the navigation open over the page.
            var page = await OpenAsync(row, mode, width);
            await page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(shots, $"{ShotName(row.Route, state)}-{mode}-{width}.png"), FullPage = true });
            var options = new AxeRunOptions { RunOnly = new RunOnlyOptions { Type = "tag", Values = s_tags } };
            var result = await page.RunAxe(mode == "dark" ? s_darkContext : s_lightContext, options);
            var violations = result.Violations.Select(violation =>
                $"{violation.Id}: {violation.Help}: {string.Join(", ", violation.Nodes.Select(node => node.Target.ToString()))}");
            faults.AddRange(DesignPageRules.OfPage(AddressOf(row), await ReadAsync(page)).Concat(violations)
                .Select(fault => $"{row.Address} ({state}, {mode}, {width}): {fault}"));

            // Each open page keeps the whole client in memory: left open, the pages of one run use up the computer's.
            await page.Context.CloseAsync();
        }

        return faults;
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

    private static string AddressOf(DesignPageRow row) =>
        row.Address ?? throw new InvalidOperationException($"{row.Route} has neither an address nor a reason to be skipped.");

    private static DesignPageRow[] Rows() =>
        JsonSerializer.Deserialize<DesignPageRow[]>(File.ReadAllText(Path.Combine(RepositoryRoot(), "_docs", "design-system", "pages.json")), JsonSerializerOptions.Web)
        ?? throw new InvalidOperationException("The list of pages is empty.");

    private static string ShotName(string route, string state)
    {
        var name = new string([.. route.Select(character => char.IsLetterOrDigit(character) ? character : '-')]).Trim('-');
        return (name.Length == 0 ? "home" : name) + (state == DesignPageRules.Demo ? "" : $"-{state}");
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

    [GeneratedRegex("""^﻿?@page "(?<route>[^"]+)"\s*$""", RegexOptions.Multiline)]
    private static partial Regex PageDirective();
}
