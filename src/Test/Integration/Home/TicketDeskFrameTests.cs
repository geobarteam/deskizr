using System.Globalization;
using Bunit;
using Deskizr.Contracts.Home;
using Deskizr.Contracts.Users;
using Deskizr.Host.TicketDesk.Client;
using Digiverse.DesignSystem.Theme;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using Shouldly;

namespace Deskizr.Test.Integration.Home;

/// <summary>
/// Spec DesignSystem: the application's frame, rendered through the client's root component on its real registrations, only the API
/// clients and the browser faked (BR-13): the design system's theme around everything and its shell around every page but the
/// first-run setup (BR-1).
/// </summary>
public sealed class TicketDeskFrameTests : DesignSystemContext
{
    private const string Shell = "[data-dv=app-shell]";
    private const string Page = "[data-dv-part=main] .body-content";
    private const string LanguageToggle = "#languageMenu button";
    private const string ProjectToggle = "#projectMenu button";
    private const string SearchField = "[role=search] input";
    private const string Navigation = "[data-dv-part=nav]";
    private const string UserName = "[data-dv=user-menu] [data-dv-part=trigger] > :not([aria-hidden])";

    private readonly IAuthApi _authApi;

    public TicketDeskFrameTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/", ["ticketdesk:HomeEnabled"] = "true" })
            .Build();
        Services.AddClient(configuration);
        _authApi = Services.AddFakeAuthApi();
        AddFakeProjectMenuApi();
        Services.RemoveAll<IHomeApi>();
        Services.AddSingleton(Substitute.For<IHomeApi>());
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    [Trait("AC", "AC-1")]
    public void The_frame_stands_around_a_page_with_the_name_and_the_mark_and_without_the_old_menu()
    {
        AddFakeSetupApi(ReadyDatabase);
        Services.GetRequiredService<NavigationManager>().NavigateTo("/about");

        var cut = Render<App>();

        cut.WaitForAssertion(() => cut.FindAll($"{Shell} {Page} article").ShouldNotBeEmpty());
        cut.FindAll("#mainNav").ShouldBeEmpty();
        cut.Find("[data-dv-part=top-bar] [data-dv=logo-name]").TextContent.ShouldBe("Deskizr");
        cut.Find("[data-dv-part=top-bar] [data-dv=logo] img").GetAttribute("src").ShouldEndWith("digiverse-mark.svg");
        cut.FindAll(".navbar-brand").ShouldBeEmpty();
        cut.FindAll("footer").Count.ShouldBe(1);
        cut.FindComponents<DigiverseThemeProvider>().Count.ShouldBe(1);
    }

    [Fact]
    [Trait("AC", "AC-34")]
    public void The_frame_offers_no_light_and_dark_toggle()
    {
        AddFakeSetupApi(ReadyDatabase);

        var cut = Render<App>();

        cut.WaitForAssertion(() => cut.FindAll(Shell).Count.ShouldBe(1));
        cut.FindAll("[data-dv=mode-toggle]").ShouldBeEmpty();
    }

    [Theory]
    [Trait("AC", "AC-6")]
    [InlineData("en-US", "Skip to content")]
    [InlineData("de-DE", "Zum Inhalt springen")]
    [InlineData("pt-BR", "Ir para o conteúdo")]
    public void The_frame_s_hidden_text_is_in_the_chosen_language(string culture, string skipLink)
    {
        AddFakeSetupApi(ReadyDatabase);
        var before = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            var cut = Render<App>();

            cut.WaitForAssertion(() => cut.FindAll("[data-dv-part=skip-link]").Select(link => link.TextContent).ShouldBe([skipLink]));
        }
        finally
        {
            CultureInfo.CurrentUICulture = before;
        }
    }

    [Fact]
    [Trait("AC", "AC-1")]
    public void While_the_setup_is_needed_the_theme_stands_without_the_shell()
    {
        AddFakeSetupApi(EmptyDatabase);

        var cut = Render<App>();

        cut.WaitForAssertion(() => cut.Find("h1").TextContent.ShouldBe("TicketDesk - First-Run Setup"));
        cut.FindComponents<DigiverseThemeProvider>().Count.ShouldBe(1);
        cut.FindAll(Shell).ShouldBeEmpty();
    }

    [Fact]
    [Trait("AC", "AC-1")]
    public void Once_the_database_is_ready_the_setup_page_keeps_no_shell_and_the_next_page_has_it()
    {
        var setup = AddFakeSetupApi(EmptyDatabase);
        var navigation = Services.GetRequiredService<NavigationManager>();
        var cut = Render<App>();
        cut.WaitForAssertion(() => navigation.Uri.ShouldEndWith("/first-run-setup"));
        setup.GetStateAsync(Arg.Any<CancellationToken>()).Returns(ReadyDatabase);
        navigation.NavigateTo("/first-run-setup/index");
        cut.WaitForAssertion(() => cut.FindAll(".panel-success").ShouldNotBeEmpty());
        cut.FindAll(Shell).ShouldBeEmpty();

        navigation.NavigateTo("/about");

        cut.WaitForAssertion(() => cut.FindAll($"{Shell} {Page} h1").Select(heading => heading.TextContent).ShouldBe(["About TicketDesk 2.5"]));
        cut.FindAll("h1").Count.ShouldBe(1);
    }

    /// <summary>The menu of BR-2 for each of the five kinds of visitor: Settings for an administrator only (DEV-56), whatever the screen.</summary>
    [Theory]
    [Trait("AC", "AC-2")]
    [InlineData(null, new string[0], new string[0], new[] { "Sign In /user/sign-in" })]
    [InlineData(TicketDeskRoles.PendingUsers, new string[0], new[] { "Pat Doe" }, new string[0])]
    [InlineData(TicketDeskRoles.InternalUsers, new string[0], new[] { "Pat Doe" }, new string[0])]
    [InlineData(TicketDeskRoles.HelpDeskUsers, new string[0], new[] { "Pat Doe" }, new string[0])]
    [InlineData(TicketDeskRoles.Administrators, new[] { "Settings" }, new[] { "Pat Doe" }, new string[0])]
    public void Each_kind_of_visitor_sees_exactly_their_entries(string? role, string[] groups, string[] userName, string[] visitorLinks)
    {
        AddFakeSetupApi(ReadyDatabase);
        SignIn(role);
        Services.GetRequiredService<NavigationManager>().NavigateTo("/about");

        var cut = Render<App>();

        cut.WaitForAssertion(() => (cut.FindAll(UserName).Count + cut.FindAll("[data-dv-part=top-bar] a").Count).ShouldBe(1));
        Links(cut, $"{Navigation} a").ShouldBe(["Home /", "Ticket Center /tickets", "New Ticket /ticket/new", "About /about"]);
        cut.FindAll($"{Navigation} li > button").Select(group => group.TextContent.Trim()).ShouldBe(groups);
        cut.FindAll(UserName).Select(name => name.TextContent).ShouldBe(userName);
        Links(cut, "[data-dv-part=top-bar] a").ShouldBe(visitorLinks);
    }

    /// <summary>
    /// The top bar in each language, with two projects and a term typed, so that MudBlazor's button to clear the field shows: every name a
    /// screen reader tells there, in the page's order. "Project: " is English in every language on the original too.
    /// </summary>
    [Theory]
    [Trait("AC", "AC-6")]
    [InlineData("en-US", "Search", "All Projects", new[] { "Toggle navigation", "Clear", "Search", "Project: All Projects", "Language" })]
    [InlineData("de-DE", "Suche", "Alle Projekte", new[] { "Navigation umschalten", "Leeren", "Suche", "Project: Alle Projekte", "Sprache" })]
    [InlineData("pt-BR", "Busca", "Todos Projetos", new[] { "Alternar navegação", "Limpar", "Busca", "Project: Todos Projetos", "Idioma" })]
    public void The_top_bar_is_in_the_chosen_language(string culture, string search, string allProjects, string[] names)
    {
        AddFakeSetupApi(ReadyDatabase);
        AddFakeProjectMenuApi(new(1, "Default"), new(2, "NullSoft"));
        SignIn(TicketDeskRoles.InternalUsers);
        var before = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            var cut = RenderInLayout(_ => { });
            cut.WaitForAssertion(() => cut.FindAll(ProjectToggle).Select(toggle => toggle.TextContent.Trim()).ShouldBe([allProjects]));

            cut.Find(SearchField).Input("printer");

            cut.WaitForAssertion(() => cut.FindAll("[data-dv-part=top-bar] button").Select(button => button.GetAttribute("aria-label")).ShouldBe(names));
            cut.Find(LanguageToggle).TextContent.Trim().ShouldBe(names[^1]);
            cut.Find("[role=search] label").TextContent.Trim().ShouldBe(search);
        }
        finally
        {
            CultureInfo.CurrentUICulture = before;
        }
    }

    /// <summary>The project switch is a signed-in user's, and only with two projects or more (the API answers none for fewer); search and language are everybody's.</summary>
    [Theory]
    [Trait("AC", "AC-2")]
    [InlineData(null)]
    [InlineData(TicketDeskRoles.InternalUsers)]
    public void Without_a_choice_of_projects_the_top_bar_has_search_and_language_only(string? role)
    {
        AddFakeSetupApi(ReadyDatabase);
        SignIn(role);

        var cut = RenderInLayout(_ => { });

        cut.WaitForAssertion(() => (cut.FindAll(UserName).Count + cut.FindAll("#loginLink").Count).ShouldBe(1));
        cut.FindAll(ProjectToggle).ShouldBeEmpty();
        cut.FindAll(SearchField).Count.ShouldBe(1);
        cut.FindAll(LanguageToggle).Count.ShouldBe(1);
    }

    /// <summary>The search opens the address the original's form asks for, <c>/search?term=</c>, and the field is empty for the next one.</summary>
    [Theory]
    [Trait("AC", "AC-5")]
    [InlineData("periscope", "http://localhost/search?term=periscope")]
    [InlineData("a&b #1 é", "http://localhost/search?term=a%26b%20%231%20%C3%A9")]
    [InlineData("", "http://localhost/search?term=")]
    public void A_search_from_the_top_bar_opens_the_search_page_with_its_term(string term, string address)
    {
        AddFakeSetupApi(ReadyDatabase);
        SignIn(TicketDeskRoles.InternalUsers);
        var navigation = Services.GetRequiredService<NavigationManager>();
        var cut = RenderInLayout(_ => { });
        cut.WaitForAssertion(() => cut.FindAll(SearchField).Count.ShouldBe(1));
        cut.Find(SearchField).Input(term);

        cut.Find("[role=search]").Submit();

        cut.WaitForAssertion(() => navigation.Uri.ShouldBe(address));
        cut.Find(SearchField).GetAttribute("value").ShouldBeNullOrEmpty();
    }

    /// <summary>
    /// The entry of the current page is marked for a screen reader on the addresses the original marks it on
    /// (<c>_Layout.cshtml:66, 71, 80, 84, 87, 117</c>), whatever their case, and on no other.
    /// </summary>
    [Theory]
    [Trait("AC", "AC-3")]
    [InlineData("/", new[] { "Home" })]
    [InlineData("/?from=mail", new[] { "Home" })]
    [InlineData("/index", new[] { "Home" })]
    [InlineData("/Index", new[] { "Home" })]
    [InlineData("/about", new[] { "About" })]
    [InlineData("/tickets", new[] { "Ticket Center" })]
    [InlineData("/tickets/opentickets/2", new[] { "Ticket Center" })]
    [InlineData("/tickets/filterList", new string[0])]
    [InlineData("/ticket/new", new[] { "New Ticket" })]
    [InlineData("/access-denied", new string[0])]
    public void The_current_page_is_marked_in_the_navigation(string address, string[] marked)
    {
        AddFakeSetupApi(ReadyDatabase);
        SignIn(TicketDeskRoles.InternalUsers);
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/account/manage");
        var cut = RenderInLayout(_ => { });
        cut.WaitForAssertion(() => cut.FindAll($"{Navigation} a").Count.ShouldBe(4));

        navigation.NavigateTo(address);

        cut.WaitForAssertion(() => cut.FindAll($"{Navigation} [aria-current=page]").Select(entry => entry.TextContent.Trim()).ShouldBe(marked));
    }

    /// <summary>The shell knows a group by its entry: a new one on each navigation would fold what the user opened.</summary>
    [Fact]
    [Trait("AC", "AC-2")]
    public void Settings_stays_open_when_an_administrator_goes_to_another_page()
    {
        AddFakeSetupApi(ReadyDatabase);
        SignIn(TicketDeskRoles.Administrators);
        var cut = RenderInLayout(_ => { });
        cut.WaitForAssertion(() => cut.FindAll($"{Navigation} li > button").Count.ShouldBe(1));
        cut.Find($"{Navigation} li > button").Click();

        Services.GetRequiredService<NavigationManager>().NavigateTo("/about");

        cut.WaitForAssertion(() => cut.FindAll($"{Navigation} [aria-current=page]").Select(entry => entry.TextContent.Trim()).ShouldBe(["About"]));
        cut.FindAll($"{Navigation} li li a").Count.ShouldBe(6);
    }

    /// <summary>Until the API said who is signed in, nobody is offered Sign In: a signed-in user would see it flash at every load.</summary>
    [Fact]
    [Trait("AC", "AC-2")]
    public void Sign_in_is_offered_only_once_the_API_said_that_nobody_is_signed_in()
    {
        AddFakeSetupApi(ReadyDatabase);
        var answer = new TaskCompletionSource<Refit.IApiResponse<CurrentUserDto>>();
        _authApi.GetCurrentUserAsync(Arg.Any<CancellationToken>()).Returns(answer.Task);
        var cut = RenderInLayout(_ => { });
        cut.WaitForAssertion(() => cut.FindAll($"{Navigation} a").Count.ShouldBe(4));
        var before = Links(cut, "[data-dv-part=top-bar] a");

        answer.SetResult(FakeAuthApi.Response<CurrentUserDto>(System.Net.HttpStatusCode.Unauthorized, null));

        cut.WaitForAssertion(() => Links(cut, "[data-dv-part=top-bar] a").ShouldBe(["Sign In /user/sign-in"]));
        before.ShouldBeEmpty();
    }

    private void SignIn(string? role)
    {
        if (role is not null)
        {
            _authApi.SignedIn(new CurrentUserDto("pat@example.com", "Pat Doe", [role]));
        }
    }

    /// <summary>
    /// The theme and the shell render again on their own (a browser's answer, later a menu): a page rendered with them would have its
    /// right checked once more, in the middle of a redirect to sign-in.
    /// </summary>
    [Fact]
    [Trait("AC", "AC-1")]
    public void A_new_render_of_the_frame_leaves_the_page_inside_it_as_it_is()
    {
        // The API answers after the first render, as a call over the network does.
        var answer = new TaskCompletionSource<Contracts.Tickets.DatabaseStateDto>();
        AddFakeSetupApi(ReadyDatabase).GetStateAsync(Arg.Any<CancellationToken>()).Returns(answer.Task);
        var renders = 0;
        var cut = RenderInFrame(_ => renders++);
        answer.SetResult(ReadyDatabase);
        cut.WaitForAssertion(() => cut.FindAll(Shell).Count.ShouldBe(1));

        cut.Render();

        renders.ShouldBe(1);
    }

    [Fact]
    [Trait("AC", "AC-1")]
    public void When_the_database_s_state_cannot_be_read_the_frame_shows_and_the_API_is_asked_once()
    {
        var setup = AddFakeSetupApi(ReadyDatabase);
        setup.GetStateAsync(Arg.Any<CancellationToken>()).Returns<Contracts.Tickets.DatabaseStateDto>(_ => throw new HttpRequestException("connection refused"));

        var cut = Render<App>();

        cut.WaitForAssertion(() => cut.FindAll($"{Shell} {Page}").Count.ShouldBe(1));
        setup.Received(1).GetStateAsync(Arg.Any<CancellationToken>());
    }
}
