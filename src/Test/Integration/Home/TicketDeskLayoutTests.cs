using System.Globalization;
using Bunit;
using Deskizr.Host.TicketDesk.Client;
using Microsoft.Extensions.Configuration;
using Shouldly;

namespace Deskizr.Test.Integration.Home;

/// <summary>
/// P-001: the shared layout inside the frame rendered with bUnit on the client's real registrations, only the API and the browser faked:
/// the in-process twin of what the parity tests show in a browser out of process, for the mutation check (roadmap Q-6).
/// </summary>
public sealed class TicketDeskLayoutTests : DesignSystemContext
{
    private const string LanguageToggle = "#languageMenu button";
    private const string Languages = "[data-language]";

    public TicketDeskLayoutTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/", ["ticketdesk:HomeEnabled"] = "true" })
            .Build();
        Services.AddClient(configuration);
        Services.AddFakeAuthApi();
        AddFakeSetupApi(ReadyDatabase);

        // The browser is faked (BR-13): every script answers every call.
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    [Trait("Item", "P-001")]
    [Trait("AC", "AC-4")]
    public void The_language_menu_opens_on_its_button_and_lists_each_culture_TicketDesk_implements_with_its_address()
    {
        var cut = RenderInLayout(_ => { });
        cut.WaitForAssertion(() => cut.FindAll(LanguageToggle).Count.ShouldBe(1));
        var before = Links(cut, Languages);

        cut.Find(LanguageToggle).Click();

        cut.WaitForAssertion(() => Links(cut, Languages).ShouldBe([
            "English /language?name=en-US", "Português do Brasil /language?name=pt-BR", "Deutsch (Deutschland) /language?name=de-DE"]));
        before.ShouldBeEmpty();
    }

    [Fact]
    [Trait("Item", "P-001")]
    public void The_footer_runs_to_the_current_year_of_the_browser_s_clock()
    {
        var cut = RenderInFrame(_ => { });

        var year = TimeProvider.System.GetLocalNow().Year.ToString(CultureInfo.InvariantCulture);
        cut.WaitForAssertion(() => cut.FindAll("[data-dv-part=footer] p").Select(line => line.TextContent.Trim())
            .ShouldBe([$"TicketDesk v2.5 | © 2008 - {year} | NullDesk Solutions (Stephen M. Redd)"]));
    }
}
