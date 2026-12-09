namespace Deskizr.Contracts.Localization;

/// <summary>
/// The cultures TicketDesk implements, in the order the language menu lists them (the original's
/// <c>TicketDesk.Localization/CultureHelper.cs:29-33</c>). Roadmap item P-002 ports the rest of the original's culture handling.
/// </summary>
public static class CultureHelper
{
    /// <summary>The implemented cultures: the culture's name and the name the language menu shows.</summary>
    public static IReadOnlyList<KeyValuePair<string, string>> Cultures { get; } =
    [
        new("en-US", "English"),
        new("pt-BR", "Português do Brasil"),
        new("de-DE", "Deutsch (Deutschland)"),
    ];
}
