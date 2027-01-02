using Deskizr.Test.Integration.Parity;
using Microsoft.Playwright;
using Shouldly;

namespace Deskizr.Test.Integration.DesignSystem;

/// <summary>
/// Spec DesignSystem: what the frame does in a real browser, on Deskizr only (the original has no such frame, DEV-55). It shares the
/// parity tests' running application (<see cref="ParityGroup"/>), so Deskizr is started once and never twice.
/// </summary>
[Collection(ParityGroup.Name)]
public sealed class FrameBrowserTests(ParityFixture fixture) : IAsyncLifetime
{
    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => fixture.ClosePagesAsync();

    /// <summary>The design system's light page background, <c>--dv-color-background</c>, as a browser computes it.</summary>
    private const string LightBackground = "rgb(244, 246, 251)";

    private const string UserMenu = "[data-dv=user-menu] [role=button]";
    private const string UserMenuEntries = "[data-testid=menu-wrapper] [tabindex]";
    private const string Navigation = "[data-dv-part=nav]";
    private const string NavigationToggle = "[data-dv-part=nav-toggle]";

    private static readonly BrowserNewContextOptions s_phone = new() { ViewportSize = new() { Width = 390, Height = 844 } };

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

    [Fact]
    [Trait("AC", "AC-4")]
    public async Task The_user_menu_opens_with_Enter_and_closes_on_Escape_on_a_click_outside_and_after_a_choice()
    {
        var page = await SignedInAsync(new());
        var menu = page.Locator(UserMenu);
        var entries = page.Locator(UserMenuEntries);

        await menu.PressAsync("Enter");
        await Assertions.Expect(entries).ToHaveTextAsync(["My Account", "Log Off"]);
        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(entries).ToHaveCountAsync(0);

        await menu.PressAsync("Enter");
        await Assertions.Expect(entries).ToHaveCountAsync(2);
        await page.Mouse.ClickAsync(700, 600);
        await Assertions.Expect(entries).ToHaveCountAsync(0);

        await menu.PressAsync("Enter");
        await entries.GetByText("My Account").ClickAsync();
        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "account/manage").ToString());
        await Assertions.Expect(entries).ToHaveCountAsync(0);
    }

    [Fact]
    [Trait("AC", "AC-2")]
    [Trait("AC", "AC-4")]
    public async Task A_user_signs_out_with_the_keyboard_alone()
    {
        var page = await SignedInAsync(new());
        await page.Locator(UserMenu).PressAsync("Enter");

        await Assertions.Expect(page.Locator(UserMenuEntries).First).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("ArrowDown");
        await Assertions.Expect(page.Locator(UserMenuEntries, new() { HasText = "Log Off" })).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Enter");

        await Assertions.Expect(page.Locator("#loginLink")).ToBeVisibleAsync();
        await Assertions.Expect(page).ToHaveURLAsync(fixture.BaseUrl.ToString());
    }

    [Fact]
    [Trait("AC", "AC-4")]
    public async Task Settings_opens_and_leads_to_a_page_with_the_keyboard_alone()
    {
        var page = await SignedInAsync(new());
        var settings = page.Locator($"{Navigation} li > button");
        await settings.PressAsync("Enter");
        await Assertions.Expect(settings).ToHaveAttributeAsync("aria-expanded", "true");

        await page.Locator($"{Navigation} a", new() { HasText = "Manage Projects" }).PressAsync("Enter");

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "admin/projects").ToString());
        await Assertions.Expect(page.Locator($"{Navigation} [aria-current=page]")).ToHaveTextAsync("Manage Projects");
    }

    [Fact]
    [Trait("AC", "AC-5")]
    public async Task On_a_phone_the_navigation_starts_closed_opens_by_its_button_and_closes_after_a_choice()
    {
        var page = await fixture.NewPageAsync(s_phone);
        await page.GotoAsync("");
        await Assertions.Expect(page.Locator("#loginLink")).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator(Navigation)).ToBeHiddenAsync();

        await page.Locator(NavigationToggle).ClickAsync();
        await page.Locator($"{Navigation} a", new() { HasText = "About" }).ClickAsync();

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "about").ToString());
        await Assertions.Expect(page.Locator(Navigation)).ToBeHiddenAsync();
    }

    [Fact]
    [Trait("AC", "AC-5")]
    public async Task On_a_phone_a_signed_in_user_searches_and_the_frame_is_no_wider_than_the_screen()
    {
        var page = await SignedInAsync(s_phone);
        await Assertions.Expect(page.Locator(fixture.Selectors.ProjectMenuToggle)).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator(fixture.Selectors.LanguageMenuToggle)).ToBeVisibleAsync();
        (await page.EvaluateAsync<int>("() => document.documentElement.scrollWidth")).ShouldBeLessThanOrEqualTo(390);

        await page.Locator(fixture.Selectors.QuickSearchInput).FillAsync("periscope");
        await page.Locator("[role=search] button[type=submit]").ClickAsync();

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "search?term=periscope").ToString());
    }

    [Theory]
    [Trait("AC", "AC-4")]
    [InlineData("#projectMenu button", "[data-project]")]
    [InlineData("#languageMenu button", "[data-language]")]
    public async Task A_menu_of_the_top_bar_opens_with_Enter_and_closes_on_Escape_and_on_a_click_outside(string toggle, string entry)
    {
        var page = await SignedInAsync(new());
        var entries = page.Locator(entry);

        await page.Locator(toggle).PressAsync("Enter");
        await Assertions.Expect(entries).ToHaveCountAsync(3);
        await Assertions.Expect(entries.First).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(entries).ToHaveCountAsync(0);

        await page.Locator(toggle).PressAsync("Enter");
        await Assertions.Expect(entries).ToHaveCountAsync(3);
        await page.Mouse.ClickAsync(700, 600);
        await Assertions.Expect(entries).ToHaveCountAsync(0);
    }

    /// <summary>A language chosen with the keyboard: the page comes again in it, tells the browser so, and the menu is closed.</summary>
    [Fact]
    [Trait("AC", "AC-4")]
    [Trait("AC", "AC-6")]
    public async Task A_language_chosen_with_the_keyboard_is_the_page_s_language()
    {
        var page = await fixture.NewPageAsync();
        await page.GotoAsync("about");
        await Assertions.Expect(page.Locator("html")).ToHaveAttributeAsync("lang", "en-US");
        await page.Locator(fixture.Selectors.LanguageMenuToggle).PressAsync("Enter");
        await Assertions.Expect(page.Locator("[data-language]").First).ToBeFocusedAsync();

        await page.Keyboard.PressAsync("ArrowDown");
        await Assertions.Expect(page.Locator("[data-language=pt-BR]")).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Enter");

        await Assertions.Expect(page.Locator("html")).ToHaveAttributeAsync("lang", "pt-BR");
        await Assertions.Expect(page.Locator(fixture.Selectors.LanguageMenuToggle)).ToHaveTextAsync("Idioma");
        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "about").ToString());
        await Assertions.Expect(page.Locator("[data-language]")).ToHaveCountAsync(0);
    }

    /// <summary>The home page's picture came from another site, which learnt who visits (DEV-62); Deskizr's own addresses are the client's and the API's.</summary>
    [Fact]
    [Trait("AC", "AC-7")]
    [Trait("Deviation", "DEV-62")]
    public async Task The_home_page_asks_no_other_site_for_anything()
    {
        var page = await fixture.NewPageAsync();
        var asked = new System.Collections.Concurrent.ConcurrentBag<string>();
        page.Context.Request += (_, request) => asked.Add(request.Url);

        await page.GotoAsync("");
        await Assertions.Expect(page.Locator(fixture.Selectors.HomeChangeListHeading)).ToBeVisibleAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        asked.ShouldContain(address => address.StartsWith(fixture.BaseUrl.ToString(), StringComparison.Ordinal));
        asked.Where(address => address.StartsWith("http", StringComparison.Ordinal) && new Uri(address).Host != fixture.BaseUrl.Host).ShouldBeEmpty();
    }

    /// <summary>The demo administrator signed in, on the page About.</summary>
    private async Task<IPage> SignedInAsync(BrowserNewContextOptions options)
    {
        var page = await fixture.NewPageAsync(options);
        await page.GotoAsync("user/sign-in?ReturnUrl=%2Fabout");
        await page.Locator(fixture.Selectors.SignInUserNameOrEmail).FillAsync("admin@example.com");
        await page.Locator(fixture.Selectors.SignInPassword).FillAsync("123456");
        await page.Locator(fixture.Selectors.SignInSubmit).ClickAsync();
        await Assertions.Expect(page.Locator(fixture.Selectors.UserMenuToggle)).ToHaveTextAsync("Admin User");
        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "about").ToString());
        return page;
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
