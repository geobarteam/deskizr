using Deskizr.Host.TicketDesk.Client.Home;
using Deskizr.Host.TicketDesk.Client.Shared;
using Microsoft.AspNetCore.Components;
using NSubstitute;
using Shouldly;

namespace Deskizr.Test.Unit.Home;

/// <summary>
/// P-002: <c>/language?name=</c> writes the <c>_culture</c> cookie and goes back to the page it came from, or home without one, as
/// the original's <c>HomeController.SetLanguage</c> does (<c>TicketDesk.Web.Client/Controllers/HomeController.cs:25-38</c>);
/// a page of another site is not gone back to (DEV-4).
/// </summary>
public sealed class LanguageViewModelTests
{
    private const string Base = "https://localhost:7070/";

    private readonly Navigation navigation = new();
    private readonly IBrowserDocument browser = Substitute.For<IBrowserDocument>();
    private readonly List<string> steps = [];

    public LanguageViewModelTests()
    {
        browser.SetCookieAsync(Arg.Do<string>(cookie => steps.Add($"cookie {cookie}"))).Returns(Task.CompletedTask);
        navigation.Navigated += (uri, options) => steps.Add($"go {uri} forceLoad={options.ForceLoad} replace={options.ReplaceHistoryEntry}");
    }

    [Theory]
    [Trait("Item", "P-002")]
    [InlineData(null, Base)]
    [InlineData("", Base)]
    [InlineData("about", Base)]
    [InlineData("not an address", Base)]
    [InlineData("https://localhost:7070/about?from=menu", "https://localhost:7070/about?from=menu")]
    [InlineData("https://LOCALHOST:7070/index", "https://LOCALHOST:7070/index")]
    public void A_page_of_this_application_is_gone_back_to_and_no_referer_goes_home(string? referrer, string address)
    {
        LanguageViewModel.ReturnAddress(referrer, Base).ShouldBe(address);
    }

    [Theory]
    [Trait("Item", "P-002")]
    [Trait("Deviation", "DEV-4")]
    [InlineData("https://example.org/about")]
    [InlineData("https://localhost:7070.example.org/about")]
    [InlineData("http://localhost:7070/about")]
    [InlineData("https://localhost:7071/about")]
    [InlineData("https://localhost/about")]
    [InlineData("javascript:alert(1)")]
    public void A_page_of_another_site_is_not_gone_back_to_the_visitor_goes_home(string referrer)
    {
        LanguageViewModel.ReturnAddress(referrer, Base).ShouldBe(Base);
    }

    [Fact]
    [Trait("Item", "P-002")]
    public void A_page_under_another_base_path_of_the_same_site_is_not_this_application()
    {
        LanguageViewModel.ReturnAddress("https://localhost:7070/other/about", "https://localhost:7070/app/").ShouldBe("https://localhost:7070/app/");
    }

    /// <summary>Chosen from the menu (a navigation inside the client), the language goes back to the page the menu was on.</summary>
    [Fact]
    [Trait("Item", "P-002")]
    public async Task Chosen_from_a_page_of_the_client_the_cookie_is_written_then_that_page_is_loaded_again()
    {
        var referrer = new NavigationReferrer(navigation);
        navigation.NavigateTo("/about?from=menu");
        navigation.NavigateTo("/language?name=de-DE");

        await ViewModel(referrer).ChooseAsync("de-DE");

        steps.Skip(2).ShouldBe([
            $"cookie {ClientCulture.Cookie("de-DE", TimeProvider.System)}",
            "go https://localhost:7070/about?from=menu forceLoad=True replace=True",
        ]);
        await browser.DidNotReceive().GetReferrerAsync();
    }

    /// <summary>Opened as the first page of a visit, the language goes back to the document's Referer.</summary>
    [Fact]
    [Trait("Item", "P-002")]
    public async Task Opened_first_the_language_goes_back_to_the_referer_of_the_document()
    {
        var referrer = new NavigationReferrer(navigation);
        browser.GetReferrerAsync().Returns("https://localhost:7070/index");

        await ViewModel(referrer).ChooseAsync("pt-BR");

        steps.ShouldBe([
            $"cookie {ClientCulture.Cookie("pt-BR", TimeProvider.System)}",
            "go https://localhost:7070/index forceLoad=True replace=True",
        ]);
    }

    [Fact]
    [Trait("Item", "P-002")]
    public async Task Opened_first_without_a_referer_the_language_goes_home()
    {
        var referrer = new NavigationReferrer(navigation);
        browser.GetReferrerAsync().Returns(string.Empty);

        await ViewModel(referrer).ChooseAsync(null);

        steps.ShouldBe([
            $"cookie {ClientCulture.Cookie(null, TimeProvider.System)}",
            $"go {Base} forceLoad=True replace=True",
        ]);
    }

    [Fact]
    [Trait("Item", "P-002")]
    public void The_referrer_is_the_page_before_the_current_one()
    {
        var referrer = new NavigationReferrer(navigation);
        referrer.Previous.ShouldBeNull();

        navigation.NavigateTo("/about");
        referrer.Previous.ShouldBe("https://localhost:7070/language?name=en-US");

        navigation.NavigateTo("/index");
        referrer.Previous.ShouldBe("https://localhost:7070/about");
    }

    private LanguageViewModel ViewModel(NavigationReferrer referrer) => new(browser, referrer, navigation, TimeProvider.System);

    /// <summary>The client's navigation, opened on the language address; it keeps each navigation and reports it.</summary>
    private sealed class Navigation : NavigationManager
    {
        public Navigation() => Initialize(Base, Base + "language?name=en-US");

        public event Action<string, NavigationOptions>? Navigated;

        protected override void NavigateToCore(string uri, NavigationOptions options)
        {
            Uri = ToAbsoluteUri(uri).ToString();
            Navigated?.Invoke(Uri, options);
            NotifyLocationChanged(isInterceptedLink: false);
        }
    }
}
