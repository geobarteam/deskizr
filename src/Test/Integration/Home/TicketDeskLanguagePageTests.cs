using System.Globalization;
using System.Net;
using System.Text;
using Bunit;
using Bunit.TestDoubles;
using Deskizr.Host.TicketDesk.Client;
using Deskizr.Host.TicketDesk.Client.Home.Pages;
using Deskizr.Host.TicketDesk.Client.Shared;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Shouldly;

namespace Deskizr.Test.Integration.Home;

/// <summary>
/// P-002: the language address and the request culture on the client's real registrations, only the browser's document and the
/// network faked: the in-process twin of the parity tests, for the mutation check (roadmap Q-6). Original:
/// <c>TicketDesk.Web.Client/Controllers/HomeController.cs:25-38</c> and <c>Infrastructure/Filters/LocalizationFilter.cs</c>.
/// </summary>
public sealed class TicketDeskLanguagePageTests : BunitContext
{
    private readonly BunitJSModuleInterop _document;
    private readonly RecordingHandler _network = new();

    public TicketDeskLanguagePageTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/", ["ticketdesk:HomeEnabled"] = "true" })
            .Build();
        Services.AddClient(configuration);
        Services.AddFakeAuthApi();
        Services.ConfigureAll<HttpClientFactoryOptions>(options => options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = _network));

        // The browser's document is faked (BR-13): it keeps the cookie written and answers the Referer a test sets.
        _document = JSInterop.SetupModule("./js/document.js");
        _document.SetupVoid("setCookie", _ => true).SetVoidResult();
    }

    [Fact]
    [Trait("Item", "P-002")]
    public void Chosen_from_the_menu_of_a_page_the_cookie_is_written_and_that_page_loaded_again()
    {
        Services.GetRequiredService<NavigationReferrer>();
        var navigation = Services.GetRequiredService<BunitNavigationManager>();
        navigation.NavigateTo("/about");
        navigation.NavigateTo("/language?name=de-DE");

        Render<LanguagePage>();

        _document.Invocations["setCookie"].Single().Arguments.Single().ShouldBeOfType<string>().ShouldStartWith("_culture=de-DE; expires=");
        var last = navigation.History.First();
        last.Uri.ShouldBe("http://localhost/about");
        last.Options.ForceLoad.ShouldBeTrue();
        last.Options.ReplaceHistoryEntry.ShouldBeTrue();
    }

    [Theory]
    [Trait("Item", "P-002")]
    [InlineData("http://localhost/index", "http://localhost/index")]
    [InlineData("", "http://localhost/")]
    public void Opened_first_the_language_address_goes_back_to_the_documents_referer_or_home(string referer, string address)
    {
        // The language address is the first page the client opens: the referrer starts following the navigations there.
        Services.GetRequiredService<BunitNavigationManager>().NavigateTo("/language?name=pt-BR");
        Services.GetRequiredService<NavigationReferrer>();
        _document.Setup<string>("getReferrer").SetResult(referer);

        Render<LanguagePage>();

        _document.Invocations["setCookie"].Single().Arguments.Single().ShouldBeOfType<string>().ShouldStartWith("_culture=pt-BR; expires=");
        Services.GetRequiredService<BunitNavigationManager>().History.First().Uri.ShouldBe(address);
    }

    [Fact]
    [Trait("Item", "P-002")]
    public async Task Every_call_to_the_API_carries_the_client_s_culture()
    {
        CultureInfo.CurrentUICulture = new CultureInfo("pt-BR");

        var cut = Render<HomePage>();

        await cut.WaitForAssertionAsync(() => _network.Languages.ShouldBe(["pt-BR"]));
    }

    /// <summary>At its start the client reads the cookie through the browser's document, its script module imported once.</summary>
    [Fact]
    [Trait("Item", "P-002")]
    public async Task At_its_start_the_client_takes_the_implemented_culture_of_the_cookie()
    {
        _document.Setup<string>("getCookies").SetResult("theme=dark; _culture=pt-PT");
        var browser = Services.GetRequiredService<IBrowserDocument>();

        var culture = await ClientCulture.ReadAsync(browser);
        await browser.SetCookieAsync("_culture=pt-BR");

        culture.Name.ShouldBe("pt-BR");
        JSInterop.Invocations["import"].Count.ShouldBe(1);
    }

    /// <summary>The page tells the browser its language, so a screen reader speaks it (spec DesignSystem, BR-12).</summary>
    [Fact]
    [Trait("AC", "AC-6")]
    public async Task The_document_is_given_the_client_s_language()
    {
        _document.SetupVoid("setLanguage", _ => true).SetVoidResult();

        await Services.GetRequiredService<IBrowserDocument>().SetLanguageAsync("de-DE");

        _document.Invocations["setLanguage"].SelectMany(call => call.Arguments).ShouldBe(["de-DE"]);
    }

    /// <summary>The API's named client carries the culture as the Refit clients do.</summary>
    [Fact]
    [Trait("Item", "P-002")]
    public async Task The_named_API_client_carries_the_client_s_culture()
    {
        CultureInfo.CurrentUICulture = new CultureInfo("de-DE");
        using var client = Services.GetRequiredService<IHttpClientFactory>().CreateClient(ClientRegistration.ApiClient);

        using var response = await client.GetAsync(new Uri("api/home/hosting", UriKind.Relative));

        _network.Languages.ShouldBe(["de-DE"]);
    }

    /// <summary>The network: it answers the hosting call and keeps each request's Accept-Language.</summary>
    private sealed class RecordingHandler : HttpMessageHandler
    {
        public List<string> Languages { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Languages.Add(request.Headers.AcceptLanguage.ToString());
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"onAzureAppService":false}""", Encoding.UTF8, "application/json"),
            });
        }
    }
}
