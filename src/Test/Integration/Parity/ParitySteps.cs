using Microsoft.Playwright;

namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// The steps that depend on the kind of a control, one way per application (spec DesignSystem, Comparison tests with the original): a
/// parity test says what is done, and this class how it is done on the application of the run.
/// </summary>
public static class ParitySteps
{
    /// <summary>The choices of the port's open list; they stand outside the page's own markup, and one list is open at a time.</summary>
    private const string Choices = "[role=listbox] [role=option]";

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

    /// <summary>
    /// The choices of a list, a ticket list's filter or a field of the new ticket: the original's page holds them in the closed list too, the
    /// port's only while the list is open (DEV-55), so there it is opened; <see cref="CloseChoicesAsync"/> closes it again.
    /// </summary>
    public static async Task<ILocator> OpenChoicesAsync(this ParityFixture fixture, IPage page, string filter)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        ArgumentNullException.ThrowIfNull(page);
        if (fixture.Application == ParityApplication.Original)
        {
            return page.Locator(filter).Locator("option");
        }

        await page.Locator(filter).ClickAsync();
        return page.Locator(Choices);
    }

    /// <summary>Closes the filter <see cref="OpenChoicesAsync"/> opened, without a choice; on the original nothing is open.</summary>
    public static async Task CloseChoicesAsync(this ParityFixture fixture, IPage page)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        ArgumentNullException.ThrowIfNull(page);
        if (fixture.Application == ParityApplication.Port)
        {
            await page.Keyboard.PressAsync("Escape");
            await Assertions.Expect(page.Locator(Choices)).ToHaveCountAsync(0);
        }
    }

    /// <summary>Chooses <paramref name="text"/> in a list: the original's is the browser's own list, the port's MudBlazor's (DEV-55).</summary>
    public static async Task ChooseAsync(this ParityFixture fixture, IPage page, string filter, string text)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        ArgumentNullException.ThrowIfNull(page);
        if (fixture.Application == ParityApplication.Original)
        {
            await page.Locator(filter).SelectOptionAsync(new SelectOptionValue { Label = text });
            return;
        }

        await page.Locator(filter).ClickAsync();
        await page.Locator(Choices).GetByText(text, new() { Exact = true }).ClickAsync();
        await Assertions.Expect(page.Locator(Choices)).ToHaveCountAsync(0);
    }

    /// <summary>The list shows the choice of <paramref name="value"/>: the original's list has that value, the port's field its text (DEV-55).</summary>
    public static Task ExpectChosenAsync(this ParityFixture fixture, IPage page, string filter, string value, string text)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        ArgumentNullException.ThrowIfNull(page);
        return Assertions.Expect(page.Locator(filter)).ToHaveValueAsync(fixture.Application == ParityApplication.Original ? value : text);
    }

    /// <summary>
    /// The rows of the ticket list, each its cells up to the due date, the spaces collapsed, joined by <c>|</c>: the original has the
    /// number and the title in one cell, the port in one each (DEV-55), read here as one.
    /// </summary>
    public static async Task<string[]> TicketRowsAsync(this ParityFixture fixture, IPage page)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        ArgumentNullException.ThrowIfNull(page);
        return [.. await page.Locator(fixture.Selectors.TicketListRows).EvaluateAllAsync<string[]>(
            """
            (rows, split) => rows.map(row => {
                const cells = [...row.cells].slice(0, split ? 10 : 9).map(cell => cell.innerText.replace(/\s+/g, ' ').trim());
                return (split ? [cells[0] + ' ' + cells[1], ...cells.slice(2)] : cells).join('|');
            })
            """,
            fixture.Application == ParityApplication.Port)];
    }
}
