using Deskizr.Contracts.Localization;

namespace Deskizr.Host.TicketDesk.Api.Localization;

/// <summary>
/// Every request runs in the culture the client sends in <c>Accept-Language</c>, mapped to an implemented culture as the original
/// maps its <c>_culture</c> cookie (<c>TicketDesk.Web.Client/Infrastructure/Filters/LocalizationFilter.cs</c>, roadmap item P-002,
/// DEV-4); without one, en-US. The answer names its culture in <c>Content-Language</c>.
/// </summary>
public static class ApiLocalization
{
    public static IServiceCollection AddApiLocalization(this IServiceCollection services) =>
        services.Configure<RequestLocalizationOptions>(options =>
        {
            var cultures = CultureHelper.Cultures.Select(culture => culture.Key).ToArray();
            options.CultureInfoUseUserOverride = false; // a language's own formats, as the client's, never the server account's (DEV-54)
            options.SetDefaultCulture(CultureHelper.DefaultCulture).AddSupportedCultures(cultures).AddSupportedUICultures(cultures);
            options.ApplyCurrentCultureToResponseHeaders = true;
            options.RequestCultureProviders = [new ImplementedCultureProvider()];
        });
}
