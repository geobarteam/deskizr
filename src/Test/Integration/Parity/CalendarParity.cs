using Microsoft.Playwright;

namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// The calendar of a ticket form's date fields (bootstrap-datepicker, the original's <c>New.cshtml:59-61</c> and
/// <c>edit-ticket.js:225-227</c>) used as a user does, the same on both applications.
/// </summary>
internal static class CalendarParity
{
    private const int April = 4;

    /// <summary>The year of the days picked: the next one, so the calendar is always moved to it.</summary>
    public static int Year { get; } = DateTime.Today.Year + 1;

    /// <summary>
    /// Opens the field's calendar by entering the field (its label covers part of it on the Edit form, so not by a click), goes to April of
    /// <see cref="Year"/> and picks the day.
    /// </summary>
    public static async Task PickAprilDayAsync(IPage page, string field, int day)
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

    /// <summary>The visitor's language, as the language menu keeps it.</summary>
    public static Task SetLanguageAsync(IPage page, Uri baseUrl, string culture) =>
        page.Context.AddCookiesAsync([new Cookie { Name = "_culture", Value = culture, Url = baseUrl.ToString() }]);
}
