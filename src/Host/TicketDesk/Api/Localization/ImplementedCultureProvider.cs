using Deskizr.Contracts.Localization;
using Microsoft.AspNetCore.Localization;

namespace Deskizr.Host.TicketDesk.Api.Localization;

/// <summary>The culture of the request: the implemented culture of the language the request prefers most.</summary>
public sealed class ImplementedCultureProvider : RequestCultureProvider
{
    public override Task<ProviderCultureResult?> DetermineProviderCultureResult(HttpContext httpContext)
    {
        var preferred = httpContext.Request.GetTypedHeaders().AcceptLanguage
            .OrderByDescending(language => language.Quality ?? 1)
            .FirstOrDefault();
        var culture = CultureHelper.GetImplementedCulture(preferred?.Value.Value);
        return Task.FromResult<ProviderCultureResult?>(new ProviderCultureResult(culture));
    }
}
