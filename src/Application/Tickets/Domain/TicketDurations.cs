using System.Globalization;

namespace Deskizr.Application.Tickets.Domain;

/// <summary>
/// A duration as a ticket's forms post it, on a new ticket and on Edit: read in the user's language, as the forms show it, and a thousands
/// separator refused, never swallowed (DEV-54).
/// </summary>
public static class TicketDurations
{
    /// <summary>Reads the text typed: none for nothing typed; false for a text that is no number of the culture.</summary>
    public static bool TryRead(string? text, CultureInfo culture, out decimal? value)
    {
        value = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        if (!decimal.TryParse(text, NumberStyles.Number & ~NumberStyles.AllowThousands, culture, out var number))
        {
            return false;
        }

        value = number;
        return true;
    }
}
