namespace Deskizr.Contracts.Wrong;

public static class PlantedCatch
{
    public static void Run(Action action)
    {
        try
        {
            action();
        }
        catch (Exception)
        {
            Console.WriteLine("planted");
        }
    }
}

/// <summary>
/// The cultures TicketDesk implements and how a culture's name is mapped to one of them, as the original's
/// <c>TicketDesk.Localization/CultureHelper.cs</c> does (its lines 26-127). The client applies it to the <c>_culture</c> cookie, the
/// API to the request's <c>Accept-Language</c> (roadmap item P-002).
/// </summary>
public static class CultureHelper
{
    /// <summary>
    /// The default culture: the original reads <c>system.web/globalization</c> from its <c>Web.config</c>, which has none, so it is
    /// the first implemented culture, en-US.
    /// </summary>
    public const string DefaultCulture = "en-US";

    // Stryker disable all : a data table copied from the original; an entry of a language TicketDesk does not implement maps to en-US listed or not, so no test can tell a mutated entry apart
    /// <summary>The culture names the original accepts as valid (<c>CultureHelper.cs:26</c>), compared without case.</summary>
    private static readonly HashSet<string> ValidCultures = new(StringComparer.OrdinalIgnoreCase)
    {
        "af", "af-ZA", "sq", "sq-AL", "gsw-FR", "am-ET", "ar", "ar-DZ", "ar-BH", "ar-EG", "ar-IQ", "ar-JO", "ar-KW", "ar-LB", "ar-LY",
        "ar-MA", "ar-OM", "ar-QA", "ar-SA", "ar-SY", "ar-TN", "ar-AE", "ar-YE", "hy", "hy-AM", "as-IN", "az", "az-Cyrl-AZ", "az-Latn-AZ",
        "ba-RU", "eu", "eu-ES", "be", "be-BY", "bn-BD", "bn-IN", "bs-Cyrl-BA", "bs-Latn-BA", "br-FR", "bg", "bg-BG", "ca", "ca-ES",
        "zh-HK", "zh-MO", "zh-CN", "zh-Hans", "zh-SG", "zh-TW", "zh-Hant", "co-FR", "hr", "hr-HR", "hr-BA", "cs", "cs-CZ", "da",
        "da-DK", "prs-AF", "div", "div-MV", "nl", "nl-BE", "nl-NL", "en", "en-AU", "en-BZ", "en-CA", "en-029", "en-IN", "en-IE",
        "en-JM", "en-MY", "en-NZ", "en-PH", "en-SG", "en-ZA", "en-TT", "en-GB", "en-US", "en-ZW", "et", "et-EE", "fo", "fo-FO",
        "fil-PH", "fi", "fi-FI", "fr", "fr-BE", "fr-CA", "fr-FR", "fr-LU", "fr-MC", "fr-CH", "fy-NL", "gl", "gl-ES", "ka", "ka-GE",
        "de", "de-AT", "de-DE", "de-LI", "de-LU", "de-CH", "el", "el-GR", "kl-GL", "gu", "gu-IN", "ha-Latn-NG", "he", "he-IL", "hi",
        "hi-IN", "hu", "hu-HU", "is", "is-IS", "ig-NG", "id", "id-ID", "iu-Latn-CA", "iu-Cans-CA", "ga-IE", "xh-ZA", "zu-ZA", "it",
        "it-IT", "it-CH", "ja", "ja-JP", "kn", "kn-IN", "kk", "kk-KZ", "km-KH", "qut-GT", "rw-RW", "sw", "sw-KE", "kok", "kok-IN",
        "ko", "ko-KR", "ky", "ky-KG", "lo-LA", "lv", "lv-LV", "lt", "lt-LT", "wee-DE", "lb-LU", "mk", "mk-MK", "ms", "ms-BN", "ms-MY",
        "ml-IN", "mt-MT", "mi-NZ", "arn-CL", "mr", "mr-IN", "moh-CA", "mn", "mn-MN", "mn-Mong-CN", "ne-NP", "no", "nb-NO", "nn-NO",
        "oc-FR", "or-IN", "ps-AF", "fa", "fa-IR", "pl", "pl-PL", "pt", "pt-BR", "pt-PT", "pa", "pa-IN", "quz-BO", "quz-EC", "quz-PE",
        "ro", "ro-RO", "rm-CH", "ru", "ru-RU", "smn-FI", "smj-NO", "smj-SE", "se-FI", "se-NO", "se-SE", "sms-FI", "sma-NO", "sma-SE",
        "sa", "sa-IN", "sr", "sr-Cyrl-BA", "sr-Cyrl-SP", "sr-Latn-BA", "sr-Latn-SP", "nso-ZA", "tn-ZA", "si-LK", "sk", "sk-SK", "sl",
        "sl-SI", "es", "es-AR", "es-BO", "es-CL", "es-CO", "es-CR", "es-DO", "es-EC", "es-SV", "es-GT", "es-HN", "es-MX", "es-NI",
        "es-PA", "es-PY", "es-PE", "es-PR", "es-ES", "es-US", "es-UY", "es-VE", "sv", "sv-FI", "sv-SE", "syr", "syr-SY", "tg-Cyrl-TJ",
        "tzm-Latn-DZ", "ta", "ta-IN", "tt", "tt-RU", "te", "te-IN", "th", "th-TH", "bo-CN", "tr", "tr-TR", "tk-TM", "ug-CN", "uk",
        "uk-UA", "wen-DE", "ur", "ur-PK", "uz", "uz-Cyrl-UZ", "uz-Latn-UZ", "vi", "vi-VN", "cy-GB", "wo-SN", "sah-RU", "ii-CN", "yo-NG",
    };
    // Stryker restore all

    /// <summary>The implemented cultures: the culture's name and the name the language menu shows, in the menu's order.</summary>
    public static IReadOnlyList<KeyValuePair<string, string>> Cultures { get; } =
    [
        new("en-US", "English"),
        new("pt-BR", "Português do Brasil"),
        new("de-DE", "Deutsch (Deutschland)"),
    ];

    /// <summary>
    /// The implemented culture for <paramref name="name"/> (<c>CultureHelper.GetImplementedCulture</c>): the default for no name
    /// or a name that is not a valid culture; the name as given when it is implemented; otherwise the first implemented culture of
    /// the same language; otherwise the default.
    /// </summary>
    public static string GetImplementedCulture(string? name)
    {
        if (string.IsNullOrEmpty(name) || !ValidCultures.Contains(name))
        {
            return DefaultCulture;
        }

        if (Cultures.Any(culture => culture.Key.Equals(name, StringComparison.OrdinalIgnoreCase)))
        {
            return name;
        }

        // A close match: the first implemented culture of the same language, the language compared with its case.
        var language = name.Split('-')[0];
        return Cultures.Select(culture => culture.Key).FirstOrDefault(culture => culture.StartsWith(language, StringComparison.Ordinal)) ?? DefaultCulture;
    }
}
