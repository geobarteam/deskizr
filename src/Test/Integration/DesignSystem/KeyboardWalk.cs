using System.Text.Json;
using Deskizr.Test.Integration.Parity;
using Microsoft.Playwright;

namespace Deskizr.Test.Integration.DesignSystem;

/// <summary>What the keyboard tests share, one class per start of Deskizr: the walk of the focus over each page listed for that start.</summary>
public static class KeyboardWalk
{
    private const string PageControls = "a[href], button, input, select, textarea, [tabindex]";

    private const string DialogButtons = "[role=dialog] button";

    /// <summary>Numbers every control that is shown and remembers how each looks without the focus; a transparent one, such as a check box's input, shows it on its label.</summary>
    private const string NumberControls = """
        selector => {
            window.look = element => { const style = getComputedStyle(getComputedStyle(element).opacity === '0' ? element.closest('label') ?? element : element); return [style.outlineStyle, style.outlineWidth, style.outlineColor, style.boxShadow].join(); };
            const controls = [...document.querySelectorAll(selector)]
                .filter(element => element.tabIndex >= 0 && !element.disabled && !element.closest('[inert]') && element.checkVisibility({ visibilityProperty: true }));
            window.looks = controls.map(window.look);
            controls.forEach((element, index) => element.dataset.walk = index);
            return controls.map(element => (element.getAttribute('aria-label') || element.innerText || element.id || element.tagName).trim());
        }
        """;

    /// <summary>The number of the control that has the focus, -1 for none, and whether it looks otherwise than without it.</summary>
    private const string ReadFocus = """
        () => {
            const number = Number(document.activeElement?.dataset.walk ?? -1);
            return JSON.stringify([number, number >= 0 && window.look(document.activeElement) !== window.looks[number] ? 1 : 0]);
        }
        """;

    /// <summary>Walks every page of <paramref name="state"/> and gives every fault, with its page and width.</summary>
    public static async Task<IReadOnlyList<string>> FaultsAsync(ParityFixture fixture, string state, int width)
    {
        var faults = new List<string>();
        foreach (var row in DesignPages.Opened(state))
        {
            var page = await new DesignPages(fixture).OpenAsync(row, width: width);
            faults.AddRange((await WalkAsync(page)).Select(fault => $"{row.Address} ({width}): {fault}"));
            await page.Context.CloseAsync();
        }

        return faults;
    }

    /// <summary>Walks the open dialog with Tab, more than once round: the buttons the focus never reached or did not show on, and each time it left the dialog.</summary>
    public static async Task<IReadOnlyList<string>> OfDialogAsync(IPage page)
    {
        ArgumentNullException.ThrowIfNull(page);
        await page.Locator("[role=dialog]").FocusAsync();
        var names = await page.EvaluateAsync<string[]>(NumberControls, DialogButtons);
        var reached = new HashSet<int>();
        var faults = new List<string>();
        for (var press = 0; press < 3 * names.Length; press++)
        {
            await page.Keyboard.PressAsync("Tab");
            var focus = JsonSerializer.Deserialize<int[]>(await page.EvaluateAsync<string>(ReadFocus))!; // the script always answers two numbers
            if (!await page.EvaluateAsync<bool>("() => document.activeElement?.closest('[role=dialog]') !== null"))
            {
                faults.Add("the focus left the dialog");
            }

            if (focus[0] >= 0 && reached.Add(focus[0]) && focus[1] == 0)
            {
                faults.Add($"the focus does not show on {names[focus[0]]}");
            }
        }

        return [.. faults, .. names.Where((_, number) => !reached.Contains(number)).Select(name => $"the keyboard does not reach {name}")];
    }

    /// <summary>
    /// Walks the page with Tab from its start, once round, and gives the controls the focus never reached or did not show on. What is still old in
    /// a converted page is taken out of the walk, each until its slice: the old formatted editor keeps the Tab key for itself.
    /// </summary>
    private static async Task<IReadOnlyList<string>> WalkAsync(IPage page)
    {
        await page.EvaluateAsync("() => { document.querySelectorAll('[data-old-part]').forEach(part => part.inert = true); document.activeElement?.blur(); }");
        var names = await page.EvaluateAsync<string[]>(NumberControls, PageControls);
        var reached = new HashSet<int>();
        var faults = new List<string>();
        for (var press = 0; press <= names.Length; press++)
        {
            await page.Keyboard.PressAsync("Tab");
            var focus = JsonSerializer.Deserialize<int[]>(await page.EvaluateAsync<string>(ReadFocus))!; // the script always answers two numbers
            if (focus[0] >= 0 && reached.Add(focus[0]) && focus[1] == 0)
            {
                faults.Add($"the focus does not show on {names[focus[0]]}");
            }
        }

        return [.. faults, .. names.Where((_, number) => !reached.Contains(number)).Select(name => $"the keyboard does not reach {name}")];
    }
}
