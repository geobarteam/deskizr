using Deskizr.Host.TicketDesk.Client.Shared;
using Shouldly;

namespace Deskizr.Test.Unit.Home;

/// <summary>
/// P-002: the client runs in the culture of the <c>_culture</c> cookie, as the original's <c>LocalizationFilter</c> runs every
/// request (<c>TicketDesk.Web.Client/Infrastructure/Filters/LocalizationFilter.cs:11-20</c>), and writes the cookie as the
/// original's <c>HomeController.SetLanguage</c> does (<c>TicketDesk.Web.Client/Controllers/HomeController.cs:30-32</c>).
/// </summary>
public sealed class ClientCultureTests
{
    [Theory]
    [Trait("Item", "P-002")]
    [InlineData(null, "en-US")]
    [InlineData("", "en-US")]
    [InlineData("_culture=", "en-US")]
    [InlineData("_culture=pt-BR", "pt-BR")]
    [InlineData("theme=dark; _culture=de-AT; other=1", "de-DE")]
    [InlineData("x_culture=de-DE", "en-US")]
    [InlineData("_culture_old=de-DE", "en-US")]
    [InlineData("_culture=de-DE=x", "en-US")]
    public void The_culture_is_the_implemented_one_of_the_cookie_or_english(string? documentCookie, string culture)
    {
        ClientCulture.FromCookies(documentCookie).ShouldBe(culture);
    }

    /// <summary>The cookie holds the name as given, for the whole site, until midnight a year from the browser's today.</summary>
    [Theory]
    [Trait("Item", "P-002")]
    [InlineData("de-DE", "_culture=de-DE; expires=Fri, 10 Dec 2027 05:00:00 GMT; path=/")]
    [InlineData("fr-FR", "_culture=fr-FR; expires=Fri, 10 Dec 2027 05:00:00 GMT; path=/")]
    [InlineData(null, "_culture=; expires=Fri, 10 Dec 2027 05:00:00 GMT; path=/")]
    public void The_cookie_keeps_the_name_as_given_until_midnight_a_year_from_today(string? name, string cookie)
    {
        // 23:30 on 10 December in a zone five hours behind UTC, already 11 December in UTC: the local date counts.
        var clock = new FixedClock(
            new DateTimeOffset(2026, 12, 11, 4, 30, 0, TimeSpan.Zero),
            TimeZoneInfo.CreateCustomTimeZone("UTC-5", TimeSpan.FromHours(-5), "UTC-5", "UTC-5"));

        ClientCulture.Cookie(name, clock).ShouldBe(cookie);
    }

    /// <summary>The browser's clock at one moment, in one time zone.</summary>
    private sealed class FixedClock(DateTimeOffset now, TimeZoneInfo zone) : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => zone;

        public override DateTimeOffset GetUtcNow() => now;
    }
}
