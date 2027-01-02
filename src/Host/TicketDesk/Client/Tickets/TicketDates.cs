using System.Globalization;
using MudBlazor;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>
/// The dates of a ticket's form as texts in the visitor's language: written as the original's calendar writes them, in the order that
/// language reads (DEV-53), and read as the API reads them.
/// </summary>
public static class TicketDates
{
    /// <summary>The order a date is written in; month first in English.</summary>
    public static string Format => CultureInfo.CurrentCulture.Name switch
    {
        "de-DE" => "dd.MM.yyyy",
        "pt-BR" => "dd/MM/yyyy",
        _ => "MM/dd/yyyy",
    };

    /// <summary>What the calendar reads a text with: a text that is no date is none there, without a message of MudBlazor's.</summary>
    public static IReversibleConverter<DateTime?, string?> Converter { get; } = Conversions.From<DateTime?, string?>(
        date => date is { } day ? Write(DateOnly.FromDateTime(day)) : null,
        text => Read(text)?.ToDateTime(TimeOnly.MinValue));

    public static string Write(DateOnly date) => date.ToString(Format, CultureInfo.CurrentCulture);

    /// <summary>The day the text says in the visitor's language, or null when it is none.</summary>
    public static DateOnly? Read(string? text) => DateOnly.TryParse(text, CultureInfo.CurrentCulture, out var date) ? date : null;
}
