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
    [Theory]
    [Trait("AC", "AC-33")]
    [InlineData(1440)]
    [InlineData(390)]
    public async Task The_keyboard_reaches_every_control_of_each_converted_page_and_shows_where_it_is(int width)
    {
        var faults = await KeyboardWalk.FaultsAsync(fixture, DesignPageRules.Demo, width);

        DesignPages.Opened(DesignPageRules.Demo).ShouldNotBeEmpty();
        faults.ShouldBeEmpty();
    }

    /// <summary>The main heading has the focus on each public page a user comes to through a link, so a screen reader tells the new page.</summary>
    [Theory]
    [Trait("AC", "AC-36")]
    [InlineData("", "[data-dv-part=nav] a[href='/about']", "about", "About TicketDesk 2.5")]
    [InlineData("about", "[data-dv-part=nav] a[href='/']", "", "Welcome to TicketDesk 2.5 (beta)")]
    [InlineData("access-denied", "[data-dv=empty-state] a", "", "Welcome to TicketDesk 2.5 (beta)")]
    [InlineData("", "#loginLink", "user/sign-in", "Sign In")]
    public async Task The_main_heading_has_the_focus_after_a_navigation(string from, string link, string to, string heading)
    {
        var page = await fixture.NewPageAsync();
        await page.GotoAsync(from);

        await page.Locator(link).PressAsync("Enter");

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, to).ToString());
        await Assertions.Expect(page.Locator("h1")).ToHaveTextAsync(heading);
        await Assertions.Expect(page.Locator("h1")).ToBeFocusedAsync();
    }
}
