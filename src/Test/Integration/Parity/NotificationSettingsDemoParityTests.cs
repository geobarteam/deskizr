using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace Deskizr.Test.Integration.Parity;

/// <summary>Roadmap item P-023 in demo mode: the page shows only the demo mode alert (<c>Views/PushNotificationSettings/Index.cshtml:50-57</c>).</summary>
[Collection(ParityGroup.Name)]
public sealed class NotificationSettingsDemoParityTests(ParityFixture fixture) : IAsyncLifetime
{
    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => fixture.ClosePagesAsync();

    [Fact]
    [Trait("Item", "P-023")]
    public async Task In_demo_mode_the_page_shows_only_the_demo_alert()
    {
        var S = fixture.Selectors;
        var page = await fixture.NewPageAsync();
        await page.GotoAsync("user/sign-in");
        await page.Locator(S.SignInUserNameOrEmail).FillAsync("admin@example.com");
        await page.Locator(S.SignInPassword).FillAsync("123456");
        await page.Locator(S.SignInSubmit).ClickAsync();
        await Assertions.Expect(page).ToHaveURLAsync(fixture.BaseUrl.ToString());
        await Assertions.Expect(page.Locator(S.UserMenuToggle)).ToBeVisibleAsync();

        await page.GotoAsync("admin/push-notification-settings");

        await Assertions.Expect(page.Locator("main .alert-warning")).ToHaveTextAsync(
            new Regex(@"^\s*TicketDesk is running demo mode\. Push notifications are disabled\.\s*To turn off demo mode, please change the setting in application configuration\.\s*$"));
        await Assertions.Expect(page.Locator("main legend")).ToHaveTextAsync(new Regex(@"^\s*Push notification settings\s*$"));
        await Assertions.Expect(page.Locator(".body-content main form")).ToHaveCountAsync(0);
    }
}
