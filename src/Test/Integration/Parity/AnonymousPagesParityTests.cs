using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using Shouldly;

namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// Roadmap item P-001: the shared layout as an anonymous visitor sees it and the anonymous pages (home, about, access denied),
/// with the neutral English resources of TicketDesk.Localization. Original: <c>TicketDesk.Web.Client/Controllers/HomeController.cs</c>,
/// <c>Views/Home/Index.cshtml</c>, <c>About.cshtml</c>, <c>AccessDenied.cshtml</c>, <c>Views/Shared/_Layout.cshtml</c>,
/// <c>_UserMenu.cshtml</c>, <c>_AdminMenuItems.cshtml</c>, <c>_LanguageOptions.cshtml</c> and the resources under
/// <c>TicketDesk.Localization/Views/</c>; the reference run's settings HomeEnabled true and RegisterEnabled false
/// (<c>TicketDesk.Web.Client/Web.config:35-37</c>).
/// </summary>
[Collection(ParityGroup.Name)]
public sealed partial class AnonymousPagesParityTests(ParityFixture fixture) : IAsyncLifetime
{
    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => fixture.ClosePagesAsync();

    [Theory]
    [Trait("Item", "P-001")]
    [InlineData("")]
    [InlineData("index")]
    public async Task Home_opened_anonymously_shows_the_welcome_and_the_change_list(string route)
    {
        var page = await fixture.NewPageAsync();

        await page.GotoAsync(route);

        await Assertions.Expect(page.Locator(fixture.Selectors.HomeWelcome)).ToHaveTextAsync("Welcome to TicketDesk 2.5 (beta)");
        await Assertions.Expect(page.Locator(fixture.Selectors.HomeChangeListHeading)).ToHaveTextAsync("TD 2.5 Change List");
        await Assertions.Expect(page).ToHaveTitleAsync("TicketDesk");
        await Assertions.Expect(page.Locator(fixture.Selectors.HomeAzureAlert)).ToHaveCountAsync(0);
    }

    /// <summary>
    /// The home page leads to the project on GitHub, by a picture from another site on the original, in the page twice, for a wide screen and for a phone
    /// (<c>Views/Home/Index.cshtml</c>, whose picture says the same words), once and by those words as a text on the port (DEV-62).
    /// </summary>
    [Fact]
    [Trait("Item", "P-001")]
    [Trait("AC", "AC-7")]
    [Trait("Deviation", "DEV-62")]
    public async Task Home_leads_to_the_project_on_GitHub()
    {
        var page = await fixture.NewPageAsync();
        var (texts, pictures) = fixture.Application == ParityApplication.Original ? (new[] { "", "" }, 2) : (["Fork me on GitHub"], 0);

        await page.GotoAsync("");

        await Assertions.Expect(page.Locator(fixture.Selectors.HomeForkLink)).ToHaveTextAsync(texts);
        await Assertions.Expect(page.Locator(fixture.Selectors.HomeForkLink).GetByAltText("Fork me on GitHub")).ToHaveCountAsync(pictures);
        await Assertions.Expect(page.Locator("main img")).ToHaveCountAsync(pictures);
    }

    [Fact]
    [Trait("Item", "P-001")]
    public async Task About_shows_its_title_and_its_description()
    {
        var page = await fixture.NewPageAsync();

        await page.GotoAsync("about");

        var first = page.Locator(fixture.Selectors.AboutParagraphs).First;
        await Assertions.Expect(first).ToHaveTextAsync("TicketDesk 2.5 is an open source project hosted on GitHub.");
        await Assertions.Expect(first.Locator("a").First).ToHaveAttributeAsync("href", "https://github.com/NullDesk/TicketDesk");
        await Assertions.Expect(page).ToHaveTitleAsync("About");
    }

    [Fact]
    [Trait("Item", "P-001")]
    public async Task Access_denied_tells_an_anonymous_visitor_permission_is_denied_and_leads_home()
    {
        var page = await fixture.NewPageAsync();
        await page.GotoAsync("access-denied");

        await Assertions.Expect(page.Locator(fixture.Selectors.AccessDeniedLegend)).ToHaveTextAsync("Access Denied");
        await Assertions.Expect(page.Locator(fixture.Selectors.AccessDeniedMessage)).ToHaveTextAsync("Your user account does not have access to the requested resource.");
        await Assertions.Expect(page).ToHaveTitleAsync("TicketDesk");
        await page.Locator(fixture.Selectors.AccessDeniedHomeLink).ClickAsync();

        await Assertions.Expect(page.Locator(fixture.Selectors.HomeWelcome)).ToHaveTextAsync("Welcome to TicketDesk 2.5 (beta)");
        await Assertions.Expect(page).ToHaveURLAsync(fixture.BaseUrl.ToString());
    }

    [Theory]
    [Trait("Item", "P-001")]
    [InlineData("Home", "/")]
    [InlineData("Ticket Center", "/tickets")]
    [InlineData("New Ticket", "/ticket/new")]
    [InlineData("Sign In", "/user/sign-in")]
    [InlineData("English", "/language?name=en-US")]
    [InlineData("Português do Brasil", "/language?name=pt-BR")]
    [InlineData("Deutsch (Deutschland)", "/language?name=de-DE")]
    [InlineData("About", "/about")]
    public async Task The_layout_offers_an_anonymous_visitor_each_menu_link(string text, string href)
    {
        var page = await fixture.NewPageAsync();

        await page.GotoAsync("about");
        await fixture.ShowMenuLinksAsync(page);

        await Assertions.Expect(MenuLink(page, text))
            .ToHaveAttributeAsync("href", href);
    }

    /// <summary>
    /// The original's page holds the settings links for everybody and shows them on a phone; the port offers them to an administrator
    /// only, on every screen (DEV-56). The pages refuse a visitor on both.
    /// </summary>
    [Theory]
    [Trait("Item", "P-001")]
    [Trait("AC", "AC-2")]
    [Trait("Deviation", "DEV-56")]
    [InlineData("Manage Users", "/admin/users")]
    [InlineData("Manage Projects", "/admin/projects")]
    [InlineData("Application Settings", "/admin/application-settings")]
    [InlineData("Push Notification Settings", "/admin/push-notification-settings")]
    [InlineData("Demo Data Management", "/admin/data-management/demo")]
    [InlineData("Search Management", "/admin/search-manager")]
    public async Task The_settings_links_are_in_an_anonymous_visitor_s_menu_on_the_original_only(string text, string href)
    {
        var page = await fixture.NewPageAsync();
        string[] expected = fixture.Application == ParityApplication.Original ? [href] : [];

        await page.GotoAsync("about");

        await Assertions.Expect(page.Locator(fixture.Selectors.SignInLink)).ToHaveCountAsync(1);
        await Assertions.Expect(MenuLink(page, "Settings")).ToHaveCountAsync(expected.Length);
        (await MenuLink(page, text).EvaluateAllAsync<string[]>("links => links.map(link => link.getAttribute('href'))")).ShouldBe(expected);
        await Assertions.Expect(page.Locator(fixture.Selectors.AdminMenuToggle)).ToHaveCountAsync(0);
    }

    [Theory]
    [Trait("Item", "P-001")]
    [InlineData("Register")]
    [InlineData("My Account")]
    [InlineData("Log Off")]
    public async Task The_layout_offers_an_anonymous_visitor_no_link_of_a_signed_in_user_nor_registration(string text)
    {
        var page = await fixture.NewPageAsync();

        await page.GotoAsync("about");

        await Assertions.Expect(page.Locator(fixture.Selectors.AboutHeading)).ToHaveTextAsync("About TicketDesk 2.5");
        await Assertions.Expect(MenuLink(page, text)).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator(fixture.Selectors.SignedInBar)).ToHaveCountAsync(0);
    }

    [Fact]
    [Trait("Item", "P-001")]
    public async Task The_layout_shows_the_footer_with_the_current_year()
    {
        var page = await fixture.NewPageAsync();

        await page.GotoAsync("about");

        var year = DateTime.Now.Year.ToString(CultureInfo.InvariantCulture);
        await Assertions.Expect(page.Locator(fixture.Selectors.Footer))
            .ToHaveTextAsync($"TicketDesk v2.5 | © 2008 - {year} | NullDesk Solutions (Stephen M. Redd)");
    }

    /// <summary>The account menu of a visitor opens on a click and offers Sign In; on the port the link is there at once, in the top bar (DEV-55).</summary>
    [Fact]
    [Trait("Item", "P-001")]
    [Trait("AC", "AC-2")]
    [Trait("Deviation", "DEV-55")]
    public async Task The_account_menu_opens_on_a_click_and_offers_sign_in()
    {
        var page = await fixture.NewPageAsync();
        await page.GotoAsync("about");

        await fixture.OpenVisitorLinksAsync(page);

        await Assertions.Expect(page.Locator(fixture.Selectors.SignInLink)).ToBeVisibleAsync();
    }

    [Fact]
    [Trait("Item", "P-001")]
    public async Task The_about_link_of_the_layout_leads_from_home_to_the_about_page()
    {
        var page = await fixture.NewPageAsync();
        await page.GotoAsync("");
        await Assertions.Expect(page.Locator(fixture.Selectors.HomeWelcome)).ToHaveTextAsync("Welcome to TicketDesk 2.5 (beta)");

        await MenuLink(page, "About").ClickAsync();

        await Assertions.Expect(page.Locator(fixture.Selectors.AboutHeading)).ToHaveTextAsync("About TicketDesk 2.5");
        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "about").ToString());
    }

    /// <summary>
    /// On the port the mark is the one a screen reader tells, <c>aria-current</c> (DEV-55).
    /// The current page's menu entry is marked active (<c>Views/Shared/_Layout.cshtml:80, 117</c> through
    /// <c>HtmlHelperExtensions.IsActiveRoute</c>, which compares the route's action and controller): Home on <c>/</c> and
    /// <c>/index</c> (both <c>HomeController.Index</c>), About on <c>/about</c>, and no other entry.
    /// </summary>
    [Theory]
    [Trait("Item", "P-001")]
    [Trait("AC", "AC-3")]
    [Trait("Deviation", "DEV-55")]
    [InlineData("", "Home")]
    [InlineData("index", "Home")]
    [InlineData("about", "About")]
    public async Task The_current_pages_menu_entry_is_marked_active(string route, string entry)
    {
        var page = await fixture.NewPageAsync();

        await page.GotoAsync(route);

        await Assertions.Expect(page.Locator(fixture.Selectors.ActiveMenuEntries)).ToHaveCountAsync(1);
        await Assertions.Expect(page.Locator(fixture.Selectors.ActiveMenuEntries)).ToHaveTextAsync(entry);
    }

    /// <summary>
    /// A page of the home controller that no menu entry names marks none active (<c>HomeController.AccessDenied</c>: the
    /// action differs from Index and About), so no entry is marked for being merely on the home controller or under <c>/</c>.
    /// </summary>
    [Fact]
    [Trait("Item", "P-001")]
    public async Task No_menu_entry_is_marked_active_on_the_access_denied_page()
    {
        var page = await fixture.NewPageAsync();

        await page.GotoAsync("access-denied");

        await Assertions.Expect(page.Locator(fixture.Selectors.AccessDeniedLegend)).ToHaveTextAsync("Access Denied");
        await Assertions.Expect(page.Locator(fixture.Selectors.ActiveMenuEntries)).ToHaveCountAsync(0);
    }

    /// <summary>
    /// An open menu closes on a click anywhere outside it, as Bootstrap's dropdown does in the original (its document-wide
    /// click handler <c>clearMenus</c>, <c>Scripts/bootstrap.js:781-800, 903</c>): the account menu there; on the port, where a visitor
    /// has no such menu, the language menu (DEV-55).
    /// </summary>
    [Fact]
    [Trait("Item", "P-001")]
    [Trait("AC", "AC-4")]
    [Trait("Deviation", "DEV-55")]
    public async Task An_open_menu_closes_on_a_click_outside_it()
    {
        var page = await fixture.NewPageAsync();
        await page.GotoAsync("about");
        var (toggle, link) = fixture.VisitorMenu(page);
        await toggle.ClickAsync();
        await Assertions.Expect(link).ToBeVisibleAsync();

        await page.Locator(fixture.Selectors.AboutHeading).ClickAsync();

        await Assertions.Expect(link).ToBeHiddenAsync();
    }

    /// <summary>
    /// The header's brand link shows the TicketDesk logo: the style sheet sets it as the link's background
    /// (<c>Content/Site.css:47-52</c>, <c>url('Images/TicketDesk-2.5-mobile.png')</c>), and that image loads. On the port the top bar
    /// shows the name Deskizr beside the Digiverse mark, and that image loads (DEV-55).
    /// </summary>
    [Fact]
    [Trait("Item", "P-001")]
    [Trait("Deviation", "DEV-55")]
    public async Task The_header_brand_shows_the_logo_and_the_logo_loads()
    {
        var page = await fixture.NewPageAsync();
        await page.GotoAsync("");

        var logo = await LogoAddressAsync(page.Locator(fixture.Selectors.BrandLink));
        var response = await page.APIRequest.GetAsync(logo);

        response.Status.ShouldBe(200);
        response.Headers["content-type"].ShouldStartWith("image/");
        (await response.BodyAsync()).ShouldNotBeEmpty();
    }

    /// <summary>
    /// The site answers <c>/favicon.ico</c> with an icon, the one a browser asks for by itself: the original serves the file at
    /// its root (<c>TicketDesk.Web.Client/favicon.ico</c>, a content file of <c>TicketDesk.Web.Client.csproj:317</c>).
    /// </summary>
    [Fact]
    [Trait("Item", "P-001")]
    public async Task The_site_serves_its_favicon()
    {
        var page = await fixture.NewPageAsync();

        var response = await page.APIRequest.GetAsync(new Uri(fixture.BaseUrl, "favicon.ico").ToString());

        response.Status.ShouldBe(200);
        response.Headers["content-type"].ShouldStartWith("image/");
        (await response.BodyAsync()).ShouldNotBeEmpty();
    }

    [GeneratedRegex("""url\("(?<url>[^"]*/Images/TicketDesk-2\.5-mobile\.png)"\)""", RegexOptions.IgnoreCase)]
    private static partial Regex LogoBackground();

    /// <summary>The address of the logo's image, once the brand shows it: the original's background picture, the port's mark beside its name.</summary>
    private async Task<string> LogoAddressAsync(ILocator brand)
    {
        if (fixture.Application == ParityApplication.Port)
        {
            await Assertions.Expect(brand).ToHaveTextAsync("Deskizr");
            await Assertions.Expect(brand.Locator("img")).ToBeVisibleAsync();
            return await brand.Locator("img").EvaluateAsync<string>("image => image.src");
        }

        await Assertions.Expect(brand).ToHaveCSSAsync("background-image", LogoBackground());
        var background = await brand.EvaluateAsync<string>("element => getComputedStyle(element).backgroundImage");
        return LogoBackground().Match(background).Groups["url"].Value;
    }

    /// <summary>The menu link whose whole text, an icon aside, is <paramref name="text"/>.</summary>
    private ILocator MenuLink(IPage page, string text) =>
        page.Locator(fixture.Selectors.MenuLinks, new() { HasTextRegex = new Regex($"^\\s*{Regex.Escape(text)}\\s*$") });
}
