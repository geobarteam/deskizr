using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Shouldly;

namespace Deskizr.Test.Integration.Home;

/// <summary>
/// P-002: the API runs every request in the culture the client sends in <c>Accept-Language</c>, mapped to an implemented culture
/// as the original maps its <c>_culture</c> cookie (<c>TicketDesk.Web.Client/Infrastructure/Filters/LocalizationFilter.cs</c>,
/// <c>TicketDesk.Localization/CultureHelper.cs:72-127</c>); the answer names it in <c>Content-Language</c> (DEV-4).
/// </summary>
public sealed class TicketDeskLocalizationApiTests(ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskLocalizationApiTests> api)
    : IClassFixture<ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskLocalizationApiTests>>
{
    [Theory]
    [Trait("Item", "P-002")]
    [InlineData(null, "en-US")]
    [InlineData("de-DE", "de-DE")]
    [InlineData("pt-BR", "pt-BR")]
    [InlineData("de-de", "de-DE")]
    [InlineData("de-AT", "de-DE")]
    [InlineData("pt", "pt-BR")]
    [InlineData("fr-FR", "en-US")]
    [InlineData("fr-FR;q=0.4, pt-BR;q=0.8, de-DE;q=0.6", "pt-BR")]
    [InlineData("de-DE, pt-BR", "de-DE")]
    public async Task A_request_runs_in_the_implemented_culture_of_its_preferred_language(string? acceptLanguage, string culture)
    {
        using var client = api.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/home/hosting");
        request.Headers.TryAddWithoutValidation("Accept-Language", acceptLanguage);

        using var response = await client.SendAsync(request);

        response.Content.Headers.ContentLanguage.ShouldBe([culture]);
    }

    /// <summary>
    /// The languages' formats are their own, never the ones a server's Windows account set for its language: the client's are always the
    /// language's own, and what a page shows must read back (DEV-54).
    /// </summary>
    [Fact]
    [Trait("Item", "P-002")]
    [Trait("Deviation", "DEV-54")]
    public void The_languages_formats_do_not_follow_the_server_s_own_settings()
    {
        var options = api.Services.GetRequiredService<IOptions<RequestLocalizationOptions>>().Value;

        options.SupportedCultures!.Append(options.DefaultRequestCulture.Culture).ShouldAllBe(culture => !culture.UseUserOverride);
    }
}
