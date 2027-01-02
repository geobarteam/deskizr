using System.Globalization;
using Bunit;
using Deskizr.Contracts.Home;
using Deskizr.Contracts.Tickets;
using Deskizr.Contracts.Users;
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
    private const string Title = "[data-dv=page-header] h1[data-dv-part=title]";
    private const string ErrorHeading = "[data-dv-part=main] [data-dv=page-header] h1";
    private const string ErrorText = "[data-dv-part=main] [data-dv=empty-state] [data-dv-part=title]";

    private readonly IHomeApi _api = Substitute.For<IHomeApi>();
    private readonly IAuthApi _auth;

    public TicketDeskHomePageTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/", ["ticketdesk:HomeEnabled"] = "true" })
            .Build();
        Services.AddClient(configuration);
        _auth = Services.AddFakeAuthApi();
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

        cut.WaitForAssertion(() => cut.Find("[data-azure]").TextContent.Trim().ShouldBe("Congratulations! You appear to be running in Azure."));
        cut.Find(Title).TextContent.ShouldBe("Welcome to  TicketDesk 2.5 (beta)");
    }

    /// <summary>The link to the project on GitHub is a text, once, in English in every language; the picture from another site is gone (DEV-62).</summary>
    [Theory]
    [Trait("AC", "AC-7")]
    [Trait("Deviation", "DEV-62")]
    [InlineData("en-US", "Welcome to  TicketDesk 2.5 (beta)", "TD 2.5 Change List")]
    [InlineData("de-DE", "Willkommen bei TicketDesk 2.5 (Beta)", "TD 2.5 Change List")]
    [InlineData("pt-BR", "Bem-vindo ao TicketDesk 2.5 (beta)", "TD 2.5 Lista de Mudanças")]
    public void The_home_page_shows_its_texts_and_the_link_to_GitHub_as_a_text(string culture, string welcome, string changes)
    {
        _api.GetHostingAsync(Arg.Any<CancellationToken>()).Returns(new HostingDto(OnAzureAppService: false));
        var before = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            var cut = Render<HomePage>();

            cut.Find(Title).TextContent.ShouldBe(welcome);
            Links(cut, "a[href='https://github.com/nulldesk/ticketdesk']").ShouldBe(["Fork me on GitHub https://github.com/nulldesk/ticketdesk"]);
            cut.FindAll("img").ShouldBeEmpty();
            Links(cut, "article a").Select(link => link[(link.LastIndexOf(' ') + 1)..])
                .ShouldBe(["https://github.com/NullDesk/TicketDesk/issues", "https://github.com/NullDesk/TicketDesk/wiki"]);
            cut.Find("aside h3").TextContent.ShouldBe(changes);
            cut.FindAll("[data-azure]").ShouldBeEmpty();
        }
        finally
        {
            CultureInfo.CurrentUICulture = before;
        }
    }

    [Fact]
    [Trait("AC", "AC-7")]
    public void The_about_page_shows_its_heading_and_its_description()
    {
        var cut = Render<AboutPage>();

        cut.Find(Title).TextContent.ShouldBe("About TicketDesk 2.5");
        cut.Find("article > p").TextContent.ShouldContain("is an open source project");
        cut.Find("article > p a").GetAttribute("href").ShouldBe("https://github.com/NullDesk/TicketDesk");
    }

    [Fact]
    [Trait("Item", "P-001")]
    [Trait("AC", "AC-7")]
    [Trait("Deviation", "DEV-3")]
    public void The_home_page_shows_the_error_page_inside_the_frame_when_the_API_cannot_be_reached()
    {
        AddFakeSetupApi(ReadyDatabase);
        _api.GetHostingAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException("connection refused"));

        var cut = Render<App>();

        cut.WaitForAssertion(() => cut.Find(ErrorHeading).TextContent.ShouldBe("Error."));
        cut.Find(ErrorText).TextContent.ShouldBe("An error occurred while processing your request.");
        cut.FindAll("h1").Count.ShouldBe(1);
        cut.FindAll("article").ShouldBeEmpty();
        cut.Markup.ShouldNotContain("connection refused");
    }

    /// <summary>The same on a page that needs sign-in, here the ticket center: the frame, with the user's menu, stays around the error view.</summary>
    [Fact]
    [Trait("AC", "AC-7")]
    [Trait("Deviation", "DEV-3")]
    public void A_page_that_needs_sign_in_shows_the_error_page_inside_the_frame_when_the_API_fails()
    {
        AddFakeSetupApi(ReadyDatabase);
        AddFakeProjectMenuApi();
        _auth.SignedIn(new CurrentUserDto("pat@example.com", "Pat Doe", [TicketDeskRoles.InternalUsers]));
        var tickets = Substitute.For<ITicketsApi>();
        tickets.GetTicketListAsync(Arg.Any<string?>(), Arg.Any<int>(), Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException("connection refused"));
        Services.RemoveAll<ITicketsApi>();
        Services.AddSingleton(tickets);
        Services.GetRequiredService<NavigationManager>().NavigateTo("/tickets");

        var cut = Render<App>();

        cut.WaitForAssertion(() => cut.Find(ErrorHeading).TextContent.ShouldBe("Error."));
        cut.Find("[data-dv=user-menu]").TextContent.ShouldContain("Pat Doe");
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

        cut.WaitForAssertion(() => cut.FindAll(ErrorHeading).Select(heading => heading.TextContent).ShouldBe(["Error."]));
        cut.Find(ErrorText).TextContent.ShouldBe("An error occurred while processing your request.");
        cut.Markup.ShouldNotContain("s3cr3t");
        cut.Find("[data-dv-part=footer] p").TextContent.ShouldContain("2008 - 2026");
    }

    /// <summary>A page that fails while it renders.</summary>
    private sealed class Throwing : ComponentBase
    {
        protected override void OnInitialized() => throw new InvalidOperationException("The page's secret is s3cr3t");
    }
}
