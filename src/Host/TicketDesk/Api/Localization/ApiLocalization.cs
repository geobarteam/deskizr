using Deskizr.Contracts.Localization;
using Microsoft.AspNetCore.Localization;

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
            options.SetDefaultCulture(CultureHelper.DefaultCulture).AddSupportedCultures(cultures).AddSupportedUICultures(cultures);
            options.ApplyCurrentCultureToResponseHeaders = true;
            options.RequestCultureProviders = [new ImplementedCultureProvider()];
        });
}

/// <summary>The culture of the request: the implemented culture of the language the request prefers most.</summary>
public sealed class ImplementedCultureProvider : RequestCultureProvider
{
    public override Task<ProviderCultureResult?> DetermineProviderCultureResult(HttpContext httpContext)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        var preferred = httpContext.Request.GetTypedHeaders().AcceptLanguage
            .OrderByDescending(language => language.Quality ?? 1)
            .FirstOrDefault();
        var culture = CultureHelper.GetImplementedCulture(preferred?.Value.Value);
        return Task.FromResult<ProviderCultureResult?>(new ProviderCultureResult(culture));
    }
}
