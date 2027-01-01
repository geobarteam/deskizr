using System.Text.Json;
using Deskizr.Test.Integration.Parity;
using Microsoft.Playwright;
using Shouldly;

namespace Deskizr.Test.Integration.DesignSystem;

/// <summary>
/// Spec DesignSystem: the converted pages with the keyboard alone, on Deskizr only (DEV-55): the walk of the focus over each page of
/// <c>_docs/design-system/pages.json</c> in the demo start, and where the focus stands after a navigation.
/// </summary>
[Collection(ParityGroup.Name)]
public sealed class KeyboardBrowserTests(ParityFixture fixture)
{
    /// <summary>Numbers every control that is shown and remembers how each looks without the focus.</summary>
    private const string NumberControls = """
        () => {
            window.look = element => { const style = getComputedStyle(element); return [style.outlineStyle, style.outlineWidth, style.outlineColor, style.boxShadow].join(); };
            const controls = [...document.querySelectorAll('a[href], button, input, select, textarea, [tabindex]')]
                .filter(element => element.tabIndex >= 0 && !element.disabled && element.checkVisibility({ visibilityProperty: true }));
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

    [Theory]
    [Trait("AC", "AC-33")]
    [InlineData(1440)]
    [InlineData(390)]
    public async Task The_keyboard_reaches_every_control_of_each_converted_page_and_shows_where_it_is(int width)
    {
        var pages = DesignPages.Opened(DesignPageRules.Demo);
        var faults = new List<string>();

        foreach (var row in pages)
        {
            var page = await new DesignPages(fixture).OpenAsync(row, width: width);
            faults.AddRange((await WalkAsync(page)).Select(fault => $"{row.Address} ({width}): {fault}"));
        }

        pages.ShouldNotBeEmpty();
        faults.ShouldBeEmpty();
    }

    /// <summary>The main heading has the focus on each public page a user comes to through a link, so a screen reader tells the new page.</summary>
    [Theory]
    [Trait("AC", "AC-36")]
    [InlineData("", "[data-dv-part=nav] a[href='/about']", "about", "About TicketDesk 2.5")]
    [InlineData("about", "[data-dv-part=nav] a[href='/']", "", "Welcome to TicketDesk 2.5 (beta)")]
    [InlineData("access-denied", "[data-dv=empty-state] a", "", "Welcome to TicketDesk 2.5 (beta)")]
    public async Task The_main_heading_has_the_focus_after_a_navigation(string from, string link, string to, string heading)
    {
        var page = await fixture.NewPageAsync();
        await page.GotoAsync(from);

        await page.Locator(link).PressAsync("Enter");

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, to).ToString());
        await Assertions.Expect(page.Locator("h1")).ToHaveTextAsync(heading);
        await Assertions.Expect(page.Locator("h1")).ToBeFocusedAsync();
    }

    /// <summary>Walks the page with Tab from its start, once round, and gives the controls the focus never reached or did not show on.</summary>
    private static async Task<IReadOnlyList<string>> WalkAsync(IPage page)
    {
        await page.EvaluateAsync("() => document.activeElement?.blur()");
        var names = await page.EvaluateAsync<string[]>(NumberControls);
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
