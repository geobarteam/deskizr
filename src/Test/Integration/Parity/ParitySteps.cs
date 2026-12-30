using Microsoft.Playwright;

namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// The steps that depend on the kind of a control, one way per application (spec DesignSystem, Comparison tests with the original): a
/// parity test says what is done, and this class how it is done on the application of the run.
/// </summary>
public static class ParitySteps
{
    /// <summary>
    /// Puts every link of the menus into the page: the original's page holds those of a closed menu too, the port's only those of an open
    /// one, so there the language menu, the one menu a visitor has, is opened (DEV-55).
    /// </summary>
    public static async Task ShowMenuLinksAsync(this ParityFixture fixture, IPage page)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        ArgumentNullException.ThrowIfNull(page);
        if (fixture.Application == ParityApplication.Port)
        {
            await page.Locator(fixture.Selectors.LanguageMenuToggle).ClickAsync();
        }
    }

    /// <summary>
    /// Brings a visitor who is not signed in to their links: the original's account menu, closed until a click opens it; on the port
    /// nothing is to be opened, the links stand in the top bar (DEV-55).
    /// </summary>
    public static async Task OpenVisitorLinksAsync(this ParityFixture fixture, IPage page)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        ArgumentNullException.ThrowIfNull(page);
        if (fixture.Application == ParityApplication.Port)
        {
            return;
        }

        await Assertions.Expect(page.Locator(fixture.Selectors.SignInLink)).ToBeHiddenAsync();
        await page.Locator(fixture.Selectors.AccountMenuToggle).ClickAsync();
    }

    /// <summary>
    /// A menu a visitor can open, and a link in it: the original's account menu with Sign In; on the port, which has no such menu
    /// (DEV-55), the language menu with German.
    /// </summary>
    public static (ILocator Toggle, ILocator Link) VisitorMenu(this ParityFixture fixture, IPage page)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        ArgumentNullException.ThrowIfNull(page);
        return fixture.Application == ParityApplication.Port
            ? (page.Locator(fixture.Selectors.LanguageMenuToggle), page.Locator(fixture.Selectors.MenuLinks, new() { HasText = "Deutsch (Deutschland)" }))
            : (page.Locator(fixture.Selectors.AccountMenuToggle), page.Locator(fixture.Selectors.SignInLink));
    }
}
