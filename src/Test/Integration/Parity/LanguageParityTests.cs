using System.Text.RegularExpressions;
using Microsoft.Playwright;
using Shouldly;

namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// Roadmap item P-002: the language choice and the request culture. Original: <c>TicketDesk.Web.Client/Controllers/HomeController.cs:25-38</c>
/// (<c>/language?name=</c> writes the <c>_culture</c> cookie, expiring a year from today, and goes back to the Referer or home),
/// <c>Infrastructure/Filters/LocalizationFilter.cs</c> (every request runs in the cookie's culture, en-US without one),
/// <c>TicketDesk.Localization/CultureHelper.cs:72-127</c> (a name is mapped to an implemented culture) and the de-DE and pt-BR
/// resources under <c>TicketDesk.Localization/</c>. A Referer of another site is DEV-4's, tested on the port only.
/// </summary>
[Collection(ParityGroup.Name)]
public sealed partial class LanguageParityTests(ParityFixture fixture) : IAsyncLifetime
{
    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => fixture.ClosePagesAsync();

    private const string CultureCookie = "_culture";

    [Theory]
    [Trait("Item", "P-002")]
    [InlineData(null, "Deutsch (Deutschland)", "Über TicketDesk 2.5", "Über", "Sprache")]
    [InlineData(null, "Português do Brasil", "Sobre o TicketDesk 2.5", "Sobre", "Idioma")]
    [InlineData("de-DE", "English", "About TicketDesk 2.5", "About", "Language")]
    public async Task Choosing_a_language_in_the_menu_shows_the_same_page_again_in_that_language(
        string? before, string language, string heading, string title, string menu)
    {
        var page = await NewPageAsync(before);
        await page.GotoAsync("about");
        await Assertions.Expect(page.Locator(fixture.Selectors.AboutHeading)).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator(fixture.Selectors.AboutHeading)).Not.ToHaveTextAsync(heading);

        await page.Locator(fixture.Selectors.LanguageMenuToggle).ClickAsync();
        await MenuLink(page, language).ClickAsync();

        await Assertions.Expect(page.Locator(fixture.Selectors.AboutHeading)).ToHaveTextAsync(heading);
        await Assertions.Expect(page).ToHaveTitleAsync(title);
        await Assertions.Expect(page.Locator(fixture.Selectors.LanguageMenuToggle)).ToContainTextAsync(menu);
        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "about").ToString());
    }

    [Fact]
    [Trait("Item", "P-002")]
    public async Task The_choice_is_kept_in_the_culture_cookie_for_a_year()
    {
        var page = await NewPageAsync(null);
        await page.GotoAsync("about");

        await page.Locator(fixture.Selectors.LanguageMenuToggle).ClickAsync();
        await MenuLink(page, "Deutsch (Deutschland)").ClickAsync();
        await Assertions.Expect(page.Locator(fixture.Selectors.AboutHeading)).ToHaveTextAsync("Über TicketDesk 2.5");

        var cookie = (await page.Context.CookiesAsync([fixture.BaseUrl.ToString()])).ShouldHaveSingleItem();
        cookie.Name.ShouldBe(CultureCookie);
        cookie.Value.ShouldBe("de-DE");
        cookie.Path.ShouldBe("/");
        // Midnight a year from today (DateTime.Today.AddYears(1)); Chromium moves a server's Expires by the gap between the
        // server's Date header and its own clock, seconds at most, so the time is read to the minute.
        DateTimeOffset.FromUnixTimeSeconds((long)cookie.Expires).LocalDateTime.ShouldBe(DateTime.Today.AddYears(1), TimeSpan.FromMinutes(1));
    }

    [Theory]
    [Trait("Item", "P-002")]
    [InlineData("pt-BR", "", "HomeWelcome", "Bem-vindo ao TicketDesk 2.5 (beta)")]
    [InlineData("de-DE", "index", "HomeWelcome", "Willkommen bei TicketDesk 2.5 (Beta)")]
    [InlineData("de-DE", "access-denied", "AccessDeniedLegend", "Zugriff verweigert")]
    [InlineData("pt-BR", "about", "AboutHeading", "Sobre o TicketDesk 2.5")]
    public async Task A_later_visit_shows_every_page_in_the_language_of_the_cookie(string culture, string route, string element, string text)
    {
        var page = await NewPageAsync(culture);

        await page.GotoAsync(route);

        await Assertions.Expect(page.Locator(Selector(element))).ToHaveTextAsync(text);
    }

    /// <summary>
    /// The cookie's name is mapped to an implemented culture (<c>CultureHelper.GetImplementedCulture</c>): an implemented one is
    /// taken, another of the same language gives that language's implemented culture, anything else en-US.
    /// </summary>
    [Theory]
    [Trait("Item", "P-002")]
    [InlineData("de", "Willkommen bei TicketDesk 2.5 (Beta)")]
    [InlineData("de-de", "Willkommen bei TicketDesk 2.5 (Beta)")]
    [InlineData("pt", "Bem-vindo ao TicketDesk 2.5 (beta)")]
    [InlineData("pt-PT", "Bem-vindo ao TicketDesk 2.5 (beta)")]
    [InlineData("en-GB", "Welcome to TicketDesk 2.5 (beta)")]
    [InlineData("fr-FR", "Welcome to TicketDesk 2.5 (beta)")]
    [InlineData("xx-YY", "Welcome to TicketDesk 2.5 (beta)")]
    public async Task A_cookie_of_another_culture_shows_the_implemented_culture_of_its_language_or_english(string culture, string welcome)
    {
        var page = await NewPageAsync(culture);

        await page.GotoAsync("");

        await Assertions.Expect(page.Locator(fixture.Selectors.HomeWelcome)).ToHaveTextAsync(welcome);
    }

    /// <summary>Opened without a Referer (typed, or from a bookmark), the language address goes to the home page.</summary>
    [Theory]
    [Trait("Item", "P-002")]
    [InlineData("pt-BR", "Bem-vindo ao TicketDesk 2.5 (beta)")]
    [InlineData("de-AT", "Willkommen bei TicketDesk 2.5 (Beta)")]
    [InlineData("fr-FR", "Welcome to TicketDesk 2.5 (beta)")]
    public async Task The_language_address_without_a_referer_keeps_the_name_as_given_and_goes_home(string name, string welcome)
    {
        var page = await NewPageAsync(null);

        await page.GotoAsync($"language?name={name}");

        await Assertions.Expect(page.Locator(fixture.Selectors.HomeWelcome)).ToHaveTextAsync(welcome);
        await Assertions.Expect(page).ToHaveURLAsync(fixture.BaseUrl.ToString());
        var cookie = (await page.Context.CookiesAsync([fixture.BaseUrl.ToString()])).ShouldHaveSingleItem();
        cookie.Value.ShouldBe(name);
    }

    /// <summary>Opened with a Referer of this application, the language address goes back to that page, query included.</summary>
    [Fact]
    [Trait("Item", "P-002")]
    public async Task The_language_address_goes_back_to_the_referring_page_of_this_application()
    {
        var page = await NewPageAsync(null);
        var referer = new Uri(fixture.BaseUrl, "about?from=menu").ToString();

        await page.GotoAsync("language?name=de-DE", new() { Referer = referer });

        await Assertions.Expect(page.Locator(fixture.Selectors.AboutHeading)).ToHaveTextAsync("Über TicketDesk 2.5");
        await Assertions.Expect(page).ToHaveURLAsync(referer);
    }

    private async Task<IPage> NewPageAsync(string? culture)
    {
        var page = await fixture.NewPageAsync();
        if (culture is not null)
        {
            await page.Context.AddCookiesAsync([new Cookie { Name = CultureCookie, Value = culture, Url = fixture.BaseUrl.ToString() }]);
        }

        return page;
    }

    /// <summary>The selector of the application of this run that <paramref name="element"/> names in <see cref="ParitySelectors"/>.</summary>
    private string Selector(string element) =>
        (string)typeof(ParitySelectors).GetProperty(element)!.GetValue(fixture.Selectors)!;

    /// <summary>The menu link whose whole text, an icon aside, is <paramref name="text"/>.</summary>
    private ILocator MenuLink(IPage page, string text) =>
        page.Locator(fixture.Selectors.MenuLinks, new() { HasTextRegex = new Regex($"^\\s*{Regex.Escape(text)}\\s*$") });
}
