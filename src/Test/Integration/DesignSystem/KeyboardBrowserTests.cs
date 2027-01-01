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

    /// <summary>
    /// The same for a user who is faster than the API: the navigation stands while the API is still asked who the visitor is, and a link
    /// followed then opens its page, heading and all, only after the answer.
    /// </summary>
    [Fact]
    [Trait("AC", "AC-36")]
    public async Task The_main_heading_has_the_focus_after_a_navigation_before_the_first_page_stands()
    {
        var page = await fixture.NewPageAsync();
        var answer = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await page.RouteAsync("**/api/auth/me", async route =>
        {
            await answer.Task;
            await route.ContinueAsync();
        });
        await page.GotoAsync("");

        await page.Locator("[data-dv-part=nav] a[href='/about']").PressAsync("Enter");
        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "about").ToString());
        await Assertions.Expect(page.Locator("h1")).ToHaveCountAsync(0);
        answer.SetResult();

        await Assertions.Expect(page.Locator("h1")).ToHaveTextAsync("About TicketDesk 2.5");
        await Assertions.Expect(page.Locator("h1")).ToBeFocusedAsync();
    }

    /// <summary>The same on the pages of the own account, which a signed-in user opens by the keyboard from the account's page.</summary>
    [Theory]
    [Trait("AC", "AC-36")]
    [InlineData("account/manage", "main a[href='/account/change-password']", "account/change-password")]
    [InlineData("account/manage", "main a[href='/account/edit-profile']", "account/edit-profile")]
    [InlineData("account/edit-profile", "main a[href='/account/manage']", "account/manage")]
    public async Task The_main_heading_has_the_focus_after_a_navigation_within_the_own_account(string from, string link, string to)
    {
        var page = await new DesignPages(fixture).OpenAsync(new DesignPageRow(from, from, SignIn: true));

        await page.Locator(link).PressAsync("Enter");

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, to).ToString());
        await Assertions.Expect(page.Locator("h1")).ToHaveTextAsync("Manage your account");
        await Assertions.Expect(page.Locator("h1")).ToBeFocusedAsync();
    }
}
