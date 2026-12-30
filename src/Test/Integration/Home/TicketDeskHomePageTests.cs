using Bunit;
using Deskizr.Contracts.Home;
using Deskizr.Host.TicketDesk.Client;
using Deskizr.Host.TicketDesk.Client.Home.Pages;
using Deskizr.Host.TicketDesk.Client.Layout;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;

namespace Deskizr.Test.Integration.Home;

/// <summary>
/// P-001: the home page and the layout rendered with bUnit on the client's real registrations (BR-13), only the API client and
/// the clock faked: what the parity tests cannot show, because the reference run is never on Azure and never fails.
/// </summary>
public sealed class TicketDeskHomePageTests : DesignSystemContext
{
    private readonly IHomeApi _api = Substitute.For<IHomeApi>();

    public TicketDeskHomePageTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/", ["ticketdesk:HomeEnabled"] = "true" })
            .Build();
        Services.AddClient(configuration);
        Services.AddFakeAuthApi();
        Services.RemoveAll<IHomeApi>();
        Services.AddSingleton(_api);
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
    public void The_home_page_congratulates_a_visitor_when_the_API_runs_on_Azure()
    {
        _api.GetHostingAsync(Arg.Any<CancellationToken>()).Returns(new HostingDto(OnAzureAppService: true));

        var cut = Render<HomePage>();

        cut.WaitForAssertion(() => cut.Find(".alert-info h5").TextContent.ShouldBe("Congratulations! You appear to be running in Azure."));
        cut.Find("legend").TextContent.Trim().ShouldBe("Welcome to  TicketDesk 2.5 (beta)");
    }

    [Fact]
    [Trait("Item", "P-001")]
    [Trait("Deviation", "DEV-3")]
    public void The_home_page_shows_the_error_page_when_the_API_cannot_be_reached()
    {
        _api.GetHostingAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException("connection refused"));

        var cut = Render<HomePage>();

        cut.WaitForAssertion(() => cut.Find("hgroup h1").TextContent.ShouldBe("Error."));
        cut.Find("hgroup h2").TextContent.ShouldBe("An error occurred while processing your request.");
        cut.FindAll("legend").ShouldBeEmpty();
        cut.Markup.ShouldNotContain("connection refused");
    }

    [Fact]
    [Trait("Item", "P-001")]
    [Trait("Deviation", "DEV-3")]
    public void A_page_that_throws_shows_the_error_page_inside_the_layout_without_the_exception()
    {
        AddFakeSetupApi(ReadyDatabase);

        var cut = RenderInFrame(frame =>
        {
            frame.OpenComponent<MainLayout>(0);
            frame.AddAttribute(1, nameof(MainLayout.Body), (RenderFragment)(builder =>
            {
                builder.OpenComponent<Throwing>(0);
                builder.CloseComponent();
            }));
            frame.CloseComponent();
        });

        cut.WaitForAssertion(() => cut.FindAll("[data-dv-part=main] hgroup h1").Select(heading => heading.TextContent).ShouldBe(["Error."]));
        cut.Find("hgroup h2").TextContent.ShouldBe("An error occurred while processing your request.");
        cut.Markup.ShouldNotContain("s3cr3t");
        cut.Find("[data-dv-part=footer] p").TextContent.ShouldContain("2008 - 2026");
    }

    /// <summary>A page that fails while it renders.</summary>
    private sealed class Throwing : ComponentBase
    {
        protected override void OnInitialized() => throw new InvalidOperationException("The page's secret is s3cr3t");
    }
}
