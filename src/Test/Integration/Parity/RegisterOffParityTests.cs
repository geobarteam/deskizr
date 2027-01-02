using Microsoft.Playwright;

namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// Roadmap item P-006 with self-registration off, as both applications are configured: the register page goes home
/// (<c>UserController.cs:58-65</c>).
/// </summary>
[Collection(ParityGroup.Name)]
public sealed class RegisterOffParityTests(ParityFixture fixture) : IAsyncLifetime
{
    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => fixture.ClosePagesAsync();

    [Fact]
    [Trait("Item", "P-006")]
    public async Task With_registration_off_the_register_page_goes_home()
    {
        var page = await fixture.NewPageAsync();

        await page.GotoAsync("user/register");

        await Assertions.Expect(page).ToHaveURLAsync(fixture.BaseUrl.ToString());
        await Assertions.Expect(page.Locator(fixture.Selectors.RegisterUserName)).ToHaveCountAsync(0);
    }
}
