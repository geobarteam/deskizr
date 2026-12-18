using Bunit;
using Deskizr.Contracts.Home;
using Deskizr.Host.TicketDesk.Client;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using Shouldly;

namespace Deskizr.Test.Integration.Home;

/// <summary>
/// P-001 under DEV-28: an address no route matches shows the client's own not-found page inside the shared layout, never the
/// original's ASP.NET 404 page. Port only (DEV-28): the original answers that address with the framework's detailed error page,
/// so no parity test can assert it on both. Rendered with bUnit through the client's router on its real registrations, only the
/// API client and the clock faked (BR-13).
/// </summary>
public sealed class TicketDeskNotFoundTests : BunitContext
{
    public TicketDeskNotFoundTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/", ["ticketdesk:HomeEnabled"] = "true" })
            .Build();
        Services.AddClient(configuration);
        Services.AddFakeAuthApi();
        Services.RemoveAll<IHomeApi>();
        Services.AddSingleton(Substitute.For<IHomeApi>());

        // The first-run setup's gate in front of the router (roadmap item P-024) asks the API for the database's state: a ready database.
        var setup = Substitute.For<Contracts.Tickets.IFirstRunSetupApi>();
        setup.GetStateAsync(Arg.Any<CancellationToken>()).Returns(new Contracts.Tickets.DatabaseStateDto(true, true, true, null, false, null, null, false, null, null, null));
        Services.RemoveAll<Contracts.Tickets.IFirstRunSetupApi>();
        Services.AddSingleton(setup);
        var time = Substitute.For<TimeProvider>();
        time.GetUtcNow().Returns(new DateTimeOffset(2026, 6, 1, 12, 0, 0, TimeSpan.Zero));
        time.LocalTimeZone.Returns(TimeZoneInfo.Utc);
        Services.RemoveAll<TimeProvider>();
        Services.AddSingleton(time);

        // The browser is faked (BR-13): the layout's script module answers every call.
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    [Trait("Item", "P-001")]
    [Trait("Deviation", "DEV-28")]
    public void An_address_no_route_matches_shows_the_clients_not_found_page_inside_the_layout()
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo("/nothing-here");

        var cut = Render<App>();

        cut.WaitForAssertion(() => cut.Find("h3").TextContent.ShouldBe("Not Found"));
        cut.Find("h3 + p").TextContent.ShouldBe("Sorry, the content you are looking for does not exist.");
        cut.Find("footer p").TextContent.ShouldContain("2008 - 2026");
        cut.Markup.ShouldNotContain("The resource cannot be found.");
        cut.Markup.ShouldNotContain("Server Error");
    }
}
