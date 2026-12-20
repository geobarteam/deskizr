using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Shouldly;

namespace Deskizr.Test.Integration.Users;

/// <summary>
/// DEV-44 (security review of 2026-12-20): demo mode, whose accounts have a published password, outside the Development environment only
/// with the second setting <c>TicketDesk:AllowDemoModeOutsideDevelopment</c>, and then with a warning at start. Port only: the original has
/// no environments.
/// </summary>
public sealed class TicketDeskDemoModeStartApiTests(ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskDemoModeStartApiTests> api)
    : IClassFixture<ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskDemoModeStartApiTests>>
{
    private const string Production = "Production";

    private const string Development = "Development";

    private const string Warning =
        "Warning: Demo mode is on outside the Development environment: the demo accounts admin@example.com, staff@example.com and user@example.com sign in with the published demo password.";

    [Fact]
    [Trait("Item", "P-025")]
    [Trait("Deviation", "DEV-44")]
    public void Demo_mode_outside_development_without_the_second_setting_stops_the_start()
    {
        using var host = api.WithWebHostBuilder(builder => builder.UseEnvironment(Production).UseSetting("TicketDesk:DemoModeEnabled", "true"));

        var failure = Should.Throw<InvalidOperationException>(() => host.Server);

        failure.Message.ShouldBe(
            "TicketDesk:DemoModeEnabled is on outside the Development environment: set TicketDesk:AllowDemoModeOutsideDevelopment to true to allow it.");
    }

    [Fact]
    [Trait("Item", "P-025")]
    [Trait("Deviation", "DEV-44")]
    public async Task Demo_mode_outside_development_with_the_second_setting_starts_and_warns()
    {
        using var log = new CollectingLog(LogLevel.Warning);
        await using var host = api.WithWebHostBuilder(builder => builder.UseEnvironment(Production)
            .UseSetting("TicketDesk:DemoModeEnabled", "true").UseSetting("TicketDesk:AllowDemoModeOutsideDevelopment", "true")
            .ConfigureServices(services => services.AddSingleton<ILoggerProvider>(log)));
        using var client = host.CreateClient();

        using var live = await client.GetAsync("/health/live");

        live.StatusCode.ShouldBe(HttpStatusCode.OK);
        log.Lines.ShouldContain(Warning);
    }

    [Fact]
    [Trait("Item", "P-025")]
    [Trait("Deviation", "DEV-44")]
    public async Task Demo_mode_off_outside_development_starts_without_the_warning()
    {
        using var log = new CollectingLog(LogLevel.Warning);
        await using var host = api.WithWebHostBuilder(builder => builder.UseEnvironment(Production)
            .UseSetting("TicketDesk:DemoModeEnabled", "false").ConfigureServices(services => services.AddSingleton<ILoggerProvider>(log)));
        using var client = host.CreateClient();

        using var live = await client.GetAsync("/health/live");

        live.StatusCode.ShouldBe(HttpStatusCode.OK);
        log.Lines.ShouldNotContain(Warning);
    }

    [Fact]
    [Trait("Item", "P-025")]
    [Trait("Deviation", "DEV-44")]
    public async Task Demo_mode_in_development_starts_without_the_warning()
    {
        using var log = new CollectingLog(LogLevel.Warning);
        await using var host = api.WithWebHostBuilder(builder => builder.UseEnvironment(Development)
            .UseSetting("TicketDesk:DemoModeEnabled", "true").ConfigureServices(services => services.AddSingleton<ILoggerProvider>(log)));
        using var client = host.CreateClient();

        using var live = await client.GetAsync("/health/live");

        live.StatusCode.ShouldBe(HttpStatusCode.OK);
        log.Lines.ShouldNotContain(Warning);
    }
}
