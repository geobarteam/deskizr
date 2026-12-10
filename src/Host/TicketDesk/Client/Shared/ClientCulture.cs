using System.Globalization;
using Deskizr.Contracts.Localization;

namespace Deskizr.Host.TicketDesk.Client.Shared;

/// <summary>
/// The <c>_culture</c> cookie, which holds the language a visitor chose (roadmap item P-002): the client reads it at its start and
/// runs in its culture, as the original's <c>LocalizationFilter</c> runs every request
/// (<c>TicketDesk.Web.Client/Infrastructure/Filters/LocalizationFilter.cs:11-20</c>), and <c>/language</c> writes it as the
/// original's <c>HomeController.SetLanguage</c> does (<c>TicketDesk.Web.Client/Controllers/HomeController.cs:30-32</c>).
/// </summary>
public static class ClientCulture
{
    /// <summary>The cookie's name, the original's.</summary>
    public const string CookieName = "_culture";

    /// <summary>The culture the client runs in, read at its start from the browser's cookies (Program.Main).</summary>
    public static async Task<CultureInfo> ReadAsync(IBrowserDocument document) =>
        new(FromCookies(await document.GetCookiesAsync()));

    /// <summary>The implemented culture of the cookie in <paramref name="documentCookie"/> (the browser's <c>document.cookie</c>), or en-US without one.</summary>
    public static string FromCookies(string? documentCookie)
    {
        var value = (documentCookie ?? string.Empty)
            .Split(';', StringSplitOptions.TrimEntries)
            .Select(cookie => cookie.Split('=', 2))
            .FirstOrDefault(pair => pair.Length == 2 && pair[0] == CookieName)?[1];
        return CultureHelper.GetImplementedCulture(value);
    }

    /// <summary>
    /// The cookie that holds <paramref name="name"/> as given, for the whole site, until midnight a year from the browser's today:
    /// the original's <c>DateTime.Today.AddYears(1)</c>, in the browser's time zone.
    /// </summary>
    public static string Cookie(string? name, TimeProvider clock)
    {
        var midnight = clock.GetLocalNow().Date.AddYears(1);
        var expires = new DateTimeOffset(midnight, clock.LocalTimeZone.GetUtcOffset(midnight)).UtcDateTime;
        return $"{CookieName}={name}; expires={expires.ToString("R", CultureInfo.InvariantCulture)}; path=/";
    }
}
