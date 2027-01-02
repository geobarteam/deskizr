using Microsoft.Playwright;

namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// The parity harness's first parity test (roadmap item P-000): the about page, opened anonymously in a headless browser, shows the
/// about page's heading. It needs no database row and no sign-in, so it proves the harness alone. Original:
/// <c>TicketDesk.Web.Client/Controllers/HomeController.cs:54-58</c> (route <c>about</c>, no authorization) and
/// <c>TicketDesk.Web.Client/Views/Home/About.cshtml:22-25</c> with the neutral resource <c>About.Header</c>.
/// </summary>
[Collection(ParityGroup.Name)]
public sealed class AboutParityTests(ParityFixture fixture) : IAsyncLifetime
{
    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => fixture.ClosePagesAsync();

    [Fact]
    [Trait("Item", "P-000")]
    public async Task About_opened_anonymously_shows_the_about_heading()
    {
        var page = await fixture.NewPageAsync();

        await page.GotoAsync("about");

        await Assertions.Expect(page.Locator(fixture.Selectors.AboutHeading)).ToHaveTextAsync("About TicketDesk 2.5");
    }
}
