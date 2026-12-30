using Deskizr.Test.Integration.Parity;
using Microsoft.Playwright;

namespace Deskizr.Test.Integration.DesignSystem;

/// <summary>
/// Spec DesignSystem: what the frame does in a real browser, on Deskizr only (the original has no such frame, DEV-55). It shares the
/// parity tests' running application (<see cref="ParityGroup"/>), so Deskizr is started once and never twice.
/// </summary>
[Collection(ParityGroup.Name)]
public sealed class FrameBrowserTests(ParityFixture fixture)
{
    /// <summary>The design system's light page background, <c>--dv-color-background</c>, as a browser computes it.</summary>
    private const string LightBackground = "rgb(244, 246, 251)";

    private static readonly BrowserNewContextOptions s_darkSystem = new() { ColorScheme = ColorScheme.Dark };

    [Fact]
    [Trait("AC", "AC-34")]
    public async Task With_a_dark_system_the_frame_is_light_and_offers_no_toggle()
    {
        var page = await fixture.NewPageAsync(s_darkSystem);

        await page.GotoAsync("about");

        await Assertions.Expect(page.Locator("[data-dv=app-shell] [data-dv-part=top-bar]")).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator("html")).ToHaveAttributeAsync("data-dv-mode", "light");
        await Assertions.Expect(page.Locator("body")).ToHaveCSSAsync("background-color", LightBackground);
        await Assertions.Expect(page.Locator("[data-dv=mode-toggle]")).ToHaveCountAsync(0);
    }

    /// <summary>The loading screen, before the application has started: its start is held back by refusing the framework's script.</summary>
    [Fact]
    [Trait("AC", "AC-34")]
    public async Task With_a_dark_system_the_loading_screen_is_light()
    {
        var page = await fixture.NewPageAsync(s_darkSystem);
        await page.RouteAsync("**/_framework/**", route => route.AbortAsync());

        await page.GotoAsync("about");

        await Assertions.Expect(page.Locator(".loading-progress")).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator("body")).ToHaveCSSAsync("background-color", LightBackground);
    }
}
