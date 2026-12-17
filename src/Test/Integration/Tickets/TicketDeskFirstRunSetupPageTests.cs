using System.Net;
using System.Text;
using Bunit;
using Bunit.TestDoubles;
using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client;
using Deskizr.Host.TicketDesk.Client.Shared;
using Deskizr.Host.TicketDesk.Client.Tickets;
using Deskizr.Host.TicketDesk.Client.Tickets.Pages;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Http;
using NSubstitute;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// P-024: the first-run setup page and the gate in front of every page, rendered with bUnit on the client's real registrations (BR-13), only
/// the API clients and the browser faked: the in-process twin of <c>FirstRunSetupParityTests</c> for what the page shows
/// (<c>Views/FirstRunSetup/Index.cshtml</c> and its partials) and for the redirect of the original's <c>DbSetupFilter</c>.
/// </summary>
public sealed class TicketDeskFirstRunSetupPageTests : BunitContext
{
    private static readonly DatabaseStateDto s_empty = new(true, false, false, "Developer Edition (64-bit)", true, "localhost", null, false, "Deskizr", null, null);

    private static readonly DatabaseStateDto s_ready = s_empty with { DatabaseExists = true, IsDatabaseReady = true };

    private readonly IFirstRunSetupApi _api = Substitute.For<IFirstRunSetupApi>();

    private readonly Contracts.Users.IAuthApi _authApi;

    public TicketDeskFirstRunSetupPageTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        _authApi = Services.AddFakeAuthApi();
        Services.RemoveAll<IFirstRunSetupApi>();
        Services.AddSingleton(_api);
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    [Trait("Item", "P-024")]
    public void An_empty_database_shows_its_state_and_the_create_database_form()
    {
        _api.GetStateAsync(Arg.Any<CancellationToken>()).Returns(s_empty);

        var cut = Render<FirstRunSetupPage>();

        cut.WaitForAssertion(() => cut.FindAll(".panel > .panel-heading").Select(Text).ShouldBe(["Application Insights Info", "Database Configuration", "Create Database"]));
        cut.Find("h1").TextContent.ShouldBe("TicketDesk - First-Run Setup");
        cut.FindAll(".panel-body > .row > .col-sm-3").Select(Text).ShouldBe(["Application Insights", "Server Type", "Server Name", "Database Name", "Database Type"]);
        cut.FindAll(".panel-body > .row > .col-sm-8").Select(Text).ShouldBe(["Disabled", "LocalDb - Developer Edition (64-bit)", "localhost", "Deskizr", "SQL Catalog"]);
        cut.FindAll(".panel-footer.text-success").ShouldBeEmpty();
        cut.Find("form .alert-warning").TextContent.Trim().ShouldBe("Enter credentials for the initial administrator user account.");
        cut.FindAll("#Email, #Password, #DisplayName").Select(input => input.GetAttribute("type")).ShouldBe(["email", "password", null]);
        cut.FindAll("#Email[required], #Password[required], #DisplayName[required]").Count.ShouldBe(3);
    }

    [Fact]
    [Trait("Item", "P-024")]
    public async Task Create_database_posts_the_form_and_shows_setup_complete()
    {
        _api.GetStateAsync(Arg.Any<CancellationToken>()).Returns(s_empty, s_ready);
        var cut = Render<FirstRunSetupPage>();
        cut.WaitForAssertion(() => cut.Find("#Email"));

        cut.Find("#Email").Change("owner@example.com");
        cut.Find("#Password").Change("Setup-Pass1");
        cut.Find("#DisplayName").Change("Site Owner");
        await cut.Find("form").SubmitAsync();

        cut.WaitForAssertion(() => cut.Find(".panel-footer.text-success").TextContent.Trim().ShouldBe("Your database is configured and ready to use!"));
        await _api.Received(1).CreateDatabaseAsync(new CreateDatabase { Email = "owner@example.com", Password = "Setup-Pass1", DisplayName = "Site Owner" }, Arg.Any<CancellationToken>());
        cut.FindAll(".panel > .panel-heading").Select(Text).ShouldBe(["Application Insights Info", "Database Configuration", "Setup Complete"]);
        cut.FindAll("#Email").ShouldBeEmpty();
        cut.Find(".panel-success a").GetAttribute("href").ShouldBe("/");
        cut.Find(".panel-success a").TextContent.Trim().ShouldBe("Go to TicketDesk");
    }

    /// <summary>A password the rules refuse: the rule's message above the form, the form kept, the state not read again (DEV-41).</summary>
    [Fact]
    [Trait("Item", "P-024")]
    [Trait("Deviation", "DEV-41")]
    public async Task A_refused_password_shows_the_rules_message_and_keeps_the_form()
    {
        _api.GetStateAsync(Arg.Any<CancellationToken>()).Returns(s_empty);
        _api.CreateDatabaseAsync(Arg.Any<CreateDatabase>(), Arg.Any<CancellationToken>())
            .Returns(_ => throw PasswordRefused());
        var cut = Render<FirstRunSetupPage>();
        cut.WaitForAssertion(() => cut.Find("#Email"));

        cut.Find("#Email").Change("owner@example.com");
        cut.Find("#Password").Change("abcd");
        cut.Find("#DisplayName").Change("Site Owner");
        await cut.Find("form").SubmitAsync();

        cut.WaitForAssertion(() => cut.FindAll("form .validation-summary-errors li").Select(Text).ShouldBe(["Passwords must be at least 5 characters."]));
        cut.Find("#Email").GetAttribute("value").ShouldBe("owner@example.com");
        cut.FindAll(".panel-footer.text-success").ShouldBeEmpty();
    }

    [Fact]
    [Trait("Item", "P-024")]
    public void A_page_goes_to_the_setup_page_while_the_database_is_not_ready()
    {
        _api.GetStateAsync(Arg.Any<CancellationToken>()).Returns(s_empty);
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/tickets");

        var cut = Render<SetupGate>(parameters => parameters.AddChildContent("<p id=\"page\">the page</p>"));

        cut.WaitForAssertion(() => navigation.Uri.ShouldBe("http://localhost/first-run-setup"));
        cut.FindAll("#page").ShouldBeEmpty();
    }

    [Fact]
    [Trait("Item", "P-024")]
    public void A_page_shows_once_the_database_is_ready()
    {
        _api.GetStateAsync(Arg.Any<CancellationToken>()).Returns(s_ready);
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/tickets");

        var cut = Render<SetupGate>(parameters => parameters.AddChildContent("<p id=\"page\">the page</p>"));

        cut.WaitForAssertion(() => cut.Find("#page"));
        navigation.Uri.ShouldBe("http://localhost/tickets");
    }

    [Fact]
    [Trait("Item", "P-024")]
    public void The_form_starts_empty()
    {
        _api.GetStateAsync(Arg.Any<CancellationToken>()).Returns(s_empty);

        var cut = Render<FirstRunSetupPage>();

        cut.WaitForAssertion(() => cut.FindAll("#Email, #Password, #DisplayName").Select(input => input.GetAttribute("value") ?? string.Empty).ShouldBe([string.Empty, string.Empty, string.Empty]));
    }

    /// <summary>With the setup off the page gives way to home, as the original's <c>WhenSetupEnabled</c> redirects every setup action there.</summary>
    [Fact]
    [Trait("Item", "P-024")]
    public void With_the_setup_off_the_page_goes_home()
    {
        _api.GetStateAsync(Arg.Any<CancellationToken>()).Returns(s_ready with { SetupEnabled = false });
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/first-run-setup");

        Render<FirstRunSetupPage>();

        navigation.Uri.ShouldBe("http://localhost/");
    }

    /// <summary>Home replaces the setup page in the browser's history, as the original's redirect leaves no entry behind for Back to return to.</summary>
    [Fact]
    [Trait("Item", "P-024")]
    public void With_the_setup_off_home_replaces_the_setup_page_in_the_history()
    {
        _api.GetStateAsync(Arg.Any<CancellationToken>()).Returns(s_ready with { SetupEnabled = false });
        var navigation = Services.GetRequiredService<BunitNavigationManager>();
        navigation.NavigateTo("/first-run-setup");

        Render<FirstRunSetupPage>();

        var last = navigation.History.First();
        (last.Uri, last.Options.ReplaceHistoryEntry).ShouldBe(("/", true));
    }

    /// <summary>The original signs the visitor out each time it shows the setup page (<c>FirstRunSetupController.SetupCompleteInfo</c>).</summary>
    [Fact]
    [Trait("Item", "P-024")]
    public void A_signed_in_visitor_is_signed_out_by_the_setup_page()
    {
        _api.GetStateAsync(Arg.Any<CancellationToken>()).Returns(s_ready);
        _authApi.SignedIn(new Contracts.Users.CurrentUserDto("admin@example.com", "Admin User", ["TdAdministrators"]));

        var cut = Render<FirstRunSetupPage>();

        cut.WaitForAssertion(() => _authApi.Received(1).SignOutAsync(Arg.Any<CancellationToken>()));
    }

    [Fact]
    [Trait("Item", "P-024")]
    public void An_anonymous_visitor_is_not_signed_out()
    {
        _api.GetStateAsync(Arg.Any<CancellationToken>()).Returns(s_ready);

        var cut = Render<FirstRunSetupPage>();

        cut.WaitForAssertion(() => cut.Find(".panel-success"));
        _authApi.DidNotReceiveWithAnyArgs().SignOutAsync(default);
    }

    /// <summary>The API's 400 for a password the rules refuse, as the Refit client throws it.</summary>
    private static Refit.ApiException PasswordRefused()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://localhost:7028/api/first-run-setup/create-database");
        using var response = new HttpResponseMessage(HttpStatusCode.BadRequest)
        {
            RequestMessage = request,
            Content = new StringContent(
                """{"title":"One or more validation errors occurred.","status":400,"errors":{"Password":["Passwords must be at least 5 characters."]}}""",
                Encoding.UTF8,
                "application/problem+json"),
        };
        return Refit.ApiException.Create(request, HttpMethod.Post, response, Refit.RefitSettings.ForJsonContext(ApiJsonContext.Default)).GetAwaiter().GetResult();
    }

    private static string Text(AngleSharp.Dom.IElement element) => string.Join(' ', element.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}

/// <summary>P-024 on the client's real registrations with its real Refit client, only the network faked: the state is read and create-database posted on their routes (DEV-7).</summary>
public sealed class TicketDeskFirstRunSetupClientTests : BunitContext
{
    private readonly List<(HttpMethod Method, Uri? Uri, string? Body)> _requested = [];

    public TicketDeskFirstRunSetupClientTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.ConfigureAll<HttpClientFactoryOptions>(options => options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = new RecordingHandler(_requested)));
    }

    [Fact]
    [Trait("Item", "P-024")]
    public async Task The_state_is_read_and_create_database_is_posted_on_their_routes()
    {
        var setup = Services.GetRequiredService<IFirstRunSetupServiceDelegate>();

        var state = await setup.GetStateAsync(CancellationToken.None);
        var created = await setup.CreateDatabaseAsync(new CreateDatabase { Email = "owner@example.com", Password = "Setup-Pass1", DisplayName = "Site Owner" }, CancellationToken.None);

        state.Value.ShouldBe(new DatabaseStateDto(true, false, false, "Express Edition", true, "localhost", null, false, "Deskizr", null, null));
        created.ShouldBeEmpty();
        _requested.ShouldBe([
            (HttpMethod.Get, new Uri("https://localhost:7028/api/first-run-setup"), null),
            (HttpMethod.Post, new Uri("https://localhost:7028/api/first-run-setup/create-database"), """{"email":"owner@example.com","password":"Setup-Pass1","displayName":"Site Owner"}""")]);
    }

    private sealed class RecordingHandler(List<(HttpMethod Method, Uri? Uri, string? Body)> requested) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            requested.Add((request.Method, request.RequestUri, request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken)));
            return request.Method == HttpMethod.Get
                ? new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(
                        """{"setupEnabled":true,"databaseExists":false,"isDatabaseReady":false,"dbEdition":"Express Edition","isLocalDb":true,"serverName":"localhost","sqlInstance":null,"isFileDatabase":false,"databaseName":"Deskizr","azureWebSiteName":null,"azureSqlService":null}""",
                        Encoding.UTF8,
                        "application/json"),
                }
                : new HttpResponseMessage(HttpStatusCode.NoContent);
        }
    }
}
