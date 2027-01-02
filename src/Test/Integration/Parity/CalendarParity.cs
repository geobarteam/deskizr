using Microsoft.Playwright;

namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// The calendar of a ticket form's date fields (bootstrap-datepicker, the original's <c>New.cshtml:59-61</c> and
/// <c>edit-ticket.js:225-227</c>) used as a user does, on a new ticket and on Edit; on the port it is MudBlazor's (DEV-60).
/// </summary>
internal static class CalendarParity
{
    private const int April = 4;

    /// <summary>The port's calendar: its buttons are the arrow back, the title, the arrow on, then the months, or the days, of which those of the months beside it are hidden.</summary>
    private const int Title = 1;

    private const int Next = 2;

    private const string Days = "button[style*='--day-id']:not(.mud-hidden)";

    /// <summary>The year of the days picked: the next one, so the calendar is always moved to it.</summary>
    public static int Year { get; } = DateTime.Today.Year + 1;

    /// <summary>
    /// On the original: opens the field's calendar by entering the field (its label covers part of it on the Edit form, so not by a click), goes
    /// to April of <see cref="Year"/> and picks the day.
    /// </summary>
    private static async Task PickOnTheOriginalAsync(IPage page, string field, int day)
    {
        var calendar = page.Locator(".datepicker.dropdown-menu");
        await page.Locator(field).FocusAsync();
        await calendar.Locator(".datepicker-days .datepicker-switch").ClickAsync();
        await calendar.Locator(".datepicker-months .next").ClickAsync();
        await Assertions.Expect(calendar.Locator(".datepicker-months .datepicker-switch")).ToHaveTextAsync($"{Year}");
        await calendar.Locator(".datepicker-months span.month").Nth(April - 1).ClickAsync();
        await calendar.Locator(".datepicker-days td.day:not(.old):not(.new)").Nth(day - 1).ClickAsync();
        await Assertions.Expect(calendar).ToBeHiddenAsync();
    }

    /// <summary>
    /// Picks a day of April of <see cref="Year"/>: on the original as above; on the port the calendar opens by the button in its field, its title
    /// leads to the months and the arrow beside the year to the next.
    /// </summary>
    public static async Task PickAprilDayAsync(this ParityFixture fixture, IPage page, string field, int day)
    {
        if (fixture.Application == ParityApplication.Original)
        {
            await PickOnTheOriginalAsync(page, field, day);
            return;
        }

        var calendar = await fixture.OpenCalendarAsync(page, field);
        var buttons = calendar.Locator("button");
        await buttons.Nth(Title).ClickAsync();
        await Assertions.Expect(buttons.Nth(Title)).ToHaveTextAsync($"{Year - 1}");
        await buttons.Nth(Next).ClickAsync();
        await Assertions.Expect(buttons.Nth(Title)).ToHaveTextAsync($"{Year}");
        await buttons.Nth(Next + April).ClickAsync();
        await calendar.Locator(Days).Nth(day - 1).ClickAsync();
        await Assertions.Expect(calendar).ToHaveCountAsync(0);
    }

    /// <summary>Opens the calendar of a date: the original's by a click in the field, the port's by the button in it (DEV-60).</summary>
    public static async Task<ILocator> OpenCalendarAsync(this ParityFixture fixture, IPage page, string field)
    {
        var onPort = fixture.Application == ParityApplication.Port;
        await page.Locator(onPort ? $"[data-date]:has({field}) button" : field).ClickAsync();
        var calendar = page.Locator(onPort ? "[id^=popovercontent]:has([data-date-today])" : ".datepicker.dropdown-menu");
        await Assertions.Expect(calendar).ToBeVisibleAsync();
        return calendar;
    }

    /// <summary>Leaves an open calendar without a choice: the original's by a click in another field, the port's with Escape (DEV-60).</summary>
    public static async Task LeaveCalendarAsync(this ParityFixture fixture, IPage page, ILocator calendar, string otherField)
    {
        await (fixture.Application == ParityApplication.Port ? page.Keyboard.PressAsync("Escape") : page.Locator(otherField).ClickAsync());
        await Assertions.Expect(calendar).ToBeHiddenAsync();
    }

    /// <summary>A day of the month an open calendar shows.</summary>
    public static ILocator Day(this ParityFixture fixture, ILocator calendar, int day) =>
        fixture.Application == ParityApplication.Port ? calendar.Locator(Days).Nth(day - 1) : calendar.Locator(".datepicker-days td.day:not(.old):not(.new)").Nth(day - 1);

    /// <summary>The open calendar's Today.</summary>
    public static ILocator Today(this ParityFixture fixture, ILocator calendar) =>
        calendar.Locator(fixture.Application == ParityApplication.Port ? "[data-date-today]" : ".datepicker-days tfoot th.today");

    /// <summary>The open calendar's Clear.</summary>
    public static ILocator Clear(this ParityFixture fixture, ILocator calendar) =>
        calendar.Locator(fixture.Application == ParityApplication.Port ? "[data-date-clear]" : ".datepicker-days tfoot th.clear");

    /// <summary>The visitor's language, as the language menu keeps it.</summary>
    public static Task SetLanguageAsync(IPage page, Uri baseUrl, string culture) =>
        page.Context.AddCookiesAsync([new Cookie { Name = "_culture", Value = culture, Url = baseUrl.ToString() }]);
}
