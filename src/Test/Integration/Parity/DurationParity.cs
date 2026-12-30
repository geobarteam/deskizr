using System.Globalization;

namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// What the original makes of a duration typed on a new ticket or on Edit (DEV-54): its binding reads it in the server's own culture, here
/// this machine's, without a thousands separator, whatever the visitor's language (MVC binds the form before <c>LocalizationFilter</c> runs).
/// The new ticket page's own check lets every number through first, separators included (<c>Views/Shared/_Layout.cshtml:156-159</c>,
/// <c>Globalize.parseFloat</c>).
/// </summary>
internal static class DurationParity
{
    public const string Refused = "refused";

    /// <summary>The duration as the original saves it, or <see cref="Refused"/>.</summary>
    public static string OnTheOriginal(string typed) =>
        decimal.TryParse(typed, NumberStyles.Float, CultureInfo.CurrentCulture, out var number) ? number.ToString("0.00", CultureInfo.InvariantCulture) : Refused;
}
