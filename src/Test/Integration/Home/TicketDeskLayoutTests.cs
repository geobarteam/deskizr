using System.Globalization;
using Bunit;
using Deskizr.Host.TicketDesk.Client;
using Deskizr.Host.TicketDesk.Client.Layout;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Configuration;
using Shouldly;

namespace Deskizr.Test.Integration.Home;

/// <summary>
/// P-001: the shared layout rendered with bUnit on the client's real registrations, nothing faked: the in-process twin of what
/// the parity tests show in a browser out of process, for the mutation check (roadmap Q-6).
/// </summary>
public sealed class TicketDeskLayoutTests : BunitContext
{
    public TicketDeskLayoutTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/", ["ticketdesk:HomeEnabled"] = "true" })
            .Build();
        Services.AddClient(configuration);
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

    [Fact]
    [Trait("Item", "P-001")]
    public void The_footer_runs_to_the_current_year_of_the_browser_s_clock()
    {
        var cut = Render<MainLayout>(parameters => parameters.Add(layout => layout.Body, (RenderFragment)(_ => { })));

        var year = TimeProvider.System.GetLocalNow().Year.ToString(CultureInfo.InvariantCulture);
        cut.Find("footer p").TextContent.ShouldContain($"2008 - {year} |");
    }
}
