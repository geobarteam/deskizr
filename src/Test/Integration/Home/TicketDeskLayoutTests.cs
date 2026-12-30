using System.Globalization;
using Bunit;
using Deskizr.Host.TicketDesk.Client;
using Deskizr.Host.TicketDesk.Client.Layout;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Shouldly;

namespace Deskizr.Test.Integration.Home;

/// <summary>
/// P-001: the shared layout rendered with bUnit on the client's real registrations, nothing faked: the in-process twin of what
/// the parity tests show in a browser out of process, for the mutation check (roadmap Q-6).
/// </summary>
public sealed class TicketDeskLayoutTests : DesignSystemContext
{
    public TicketDeskLayoutTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/", ["ticketdesk:HomeEnabled"] = "true" })
            .Build();
        Services.AddClient(configuration);
        Services.AddFakeAuthApi();

        // The browser is faked (BR-13): the layout's script module answers every call, and a test that needs one sets it up.
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Theory]
    [Trait("Item", "P-001")]
    [InlineData("English", "/language?name=en-US")]
    [InlineData("Português do Brasil", "/language?name=pt-BR")]
    [InlineData("Deutsch (Deutschland)", "/language?name=de-DE")]
    public void The_language_menu_lists_each_culture_TicketDesk_implements_with_its_address(string name, string href)
    {
        var cut = Render<MainLayout>(parameters => parameters.Add(layout => layout.Body, (RenderFragment)(_ => { })));

        cut.FindAll("#main-menu-collapse a").Single(link => link.TextContent == name).GetAttribute("href").ShouldBe(href);
    }

    /// <summary>
    /// The layout hands the browser's document-wide click to its view model, as Bootstrap's <c>clearMenus</c> does in the
    /// original: once the browser reports a click outside the menus, the open menu is shown closed.
    /// </summary>
    [Fact]
    [Trait("Item", "P-001")]
    public void A_click_the_browser_reports_outside_the_menus_closes_the_open_menu()
    {
        var module = JSInterop.SetupModule("./js/layout.js");
        var listen = module.SetupVoid("closeMenusOnOutsideClick", _ => true);
        listen.SetVoidResult();
        var cut = Render<MainLayout>(parameters => parameters.Add(layout => layout.Body, (RenderFragment)(_ => { })));
        cut.Find("#main-menu-collapse a.dropdown-toggle").Click();
        cut.Find("#main-menu-collapse li.dropdown.open").ShouldNotBeNull();

        var layout = listen.Invocations.Single().Arguments[0].ShouldBeOfType<DotNetObjectReference<MainLayout>>();
        cut.InvokeAsync(layout.Value.CloseMenusAsync);

        cut.FindAll("#main-menu-collapse li.open").ShouldBeEmpty();
    }

    [Fact]
    [Trait("Item", "P-001")]
    public void The_footer_runs_to_the_current_year_of_the_browser_s_clock()
    {
        AddFakeSetupApi(ReadyDatabase);

        var cut = RenderInFrame(_ => { });

        var year = TimeProvider.System.GetLocalNow().Year.ToString(CultureInfo.InvariantCulture);
        cut.WaitForAssertion(() => cut.FindAll("[data-dv-part=footer] p").Select(line => line.TextContent.Trim())
            .ShouldBe([$"TicketDesk v2.5 | © 2008 - {year} | NullDesk Solutions (Stephen M. Redd)"]));
    }
}
