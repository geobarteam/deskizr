using System.Globalization;
using Bunit;
using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client;
using Deskizr.Host.TicketDesk.Client.Tickets.Pages;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// P-016: the search page rendered with bUnit on the client's real registrations (BR-13), only the API clients and the browser faked: the
/// in-process twin of <c>SearchParityTests</c> for what the page does (<c>Views/Search/Index.cshtml</c>): the term of the address, from its
/// query or its path, asked of the API, and each ticket found shown as the original's panel. Since slice 9 of spec DesignSystem on the
/// design system's parts (DEV-55), with a word for a search that finds nothing (DEV-59).
/// </summary>
public sealed class TicketDeskSearchPageTests : DesignSystemContext
{
    private const string Heading = "[data-dv=page-header] h1";
    private const string ProjectLine = "[data-search-project]";
    private const string Result = "[data-search-result]";
    private const string EmptyState = "[data-dv=empty-state] [data-dv-part=title]";

    private readonly ISearchApi _api = Substitute.For<ISearchApi>();

    public TicketDeskSearchPageTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        Services.AddFakeAuthApi();
        Services.RemoveAll<ISearchApi>();
        Services.AddSingleton(_api);
        JSInterop.Mode = JSRuntimeMode.Loose;
        _api.SearchAsync("periscope", Arg.Any<CancellationToken>()).Returns(new SearchResultsDto("Showing results from all projects", [Found()]));
    }

    [Fact]
    [Trait("Item", "P-016")]
    [Trait("AC", "AC-15")]
    public void The_term_of_the_query_is_searched_and_each_ticket_found_shown_with_a_link()
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo("/search?term=periscope");

        var cut = Render<SearchPage>();

        cut.WaitForAssertion(() => Texts(cut, $"{Result} :is([data-result-status], [data-result-number], h2)").ShouldBe(["Active", "#30", "Test Ticket K1"]));
        Texts(cut, Heading).ShouldBe(["Search"]);
        Texts(cut, ProjectLine).ShouldBe(["Showing results from all projects"]);
        cut.Find($"{Result} h2 a").GetAttribute("href").ShouldBe("/ticket/30");
        Texts(cut, $"{Result} [data-result-project]").ShouldBe(["Default"]);
        Texts(cut, $"{Result} [data-result-tags] li").ShouldBe(["test", "moretest"]);
        Texts(cut, $"{Result} [data-result-summary] > div").ShouldBe(
            ["Low Priority Software Problem", "Assigned To: Admin User", "Owned By: Regular User", "Updated by HelpDesk User at 12/24/2026 9:30 AM"]);
        cut.Find($"{Result} [data-result-summary] > div:nth-child(2) b").TextContent.ShouldBe("Assigned To:");
        cut.Find($"{Result} [data-result-details]").TextContent.Trim().ShouldBe("Some details\n\n...");
        cut.FindAll(EmptyState).ShouldBeEmpty();
    }

    [Fact]
    [Trait("Item", "P-016")]
    [Trait("AC", "AC-15")]
    public void The_term_of_the_path_is_searched_and_an_unassigned_ticket_is_marked_so()
    {
        _api.SearchAsync("submarine", Arg.Any<CancellationToken>()).Returns(new SearchResultsDto(null, [Found() with { AssignedToName = null, Priority = null, Tags = [] }]));

        var cut = Render<SearchPage>(parameters => parameters.Add(page => page.PathTerm, "submarine"));

        cut.WaitForAssertion(() => Texts(cut, $"{Result} [data-unassigned]").ShouldBe(["Unassigned"]));
        Texts(cut, $"{Result} [data-result-summary] > div")[0].ShouldBe("Software Problem");
        Texts(cut, $"{Result} [data-result-summary] > div")[1].ShouldBe("Assigned To: Unassigned");
        cut.FindAll(ProjectLine).ShouldBeEmpty();
        cut.FindAll($"{Result} [data-result-project]").ShouldBeEmpty();
        cut.FindAll($"{Result} [data-result-tags]").ShouldBeEmpty();
    }

    /// <summary>A click anywhere on a result's panel opens its ticket (the original's <c>Scripts/ticketdesk/search.js</c>).</summary>
    [Fact]
    [Trait("Item", "P-016")]
    [Trait("AC", "AC-15")]
    public void A_click_anywhere_on_a_result_panel_opens_its_ticket()
    {
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/search?term=periscope");
        var cut = Render<SearchPage>();
        cut.WaitForAssertion(() => cut.FindAll(Result).Count.ShouldBe(1));

        cut.Find(Result).Click();

        navigation.Uri.ShouldBe("http://localhost/ticket/30");
    }

    /// <summary>
    /// The path's term comes before the query's, as MVC binds a route value before the query string (written after the code, for the
    /// mutation check).
    /// </summary>
    [Fact]
    [Trait("Item", "P-016")]
    public void The_term_of_the_path_comes_before_the_term_of_the_query()
    {
        _api.SearchAsync("submarine", Arg.Any<CancellationToken>()).Returns(new SearchResultsDto(null, [Found()]));
        Services.GetRequiredService<NavigationManager>().NavigateTo("/search/submarine?term=periscope");

        var cut = Render<SearchPage>(parameters => parameters.Add(page => page.PathTerm, "submarine"));

        cut.WaitForAssertion(() => cut.FindAll(Result).Count.ShouldBe(1));
        cut.FindAll(ProjectLine).ShouldBeEmpty();
    }

    [Fact]
    [Trait("Item", "P-016")]
    [Trait("AC", "AC-13")]
    public async Task Without_a_term_the_page_asks_nothing_and_shows_only_its_legend()
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo("/search");

        var cut = Render<SearchPage>();

        Texts(cut, Heading).ShouldBe(["Search"]);
        cut.FindAll(Result).ShouldBeEmpty();
        cut.FindAll(EmptyState).ShouldBeEmpty();
        await _api.DidNotReceiveWithAnyArgs().SearchAsync(default, default);
    }

    /// <summary>LD-5 (DEV-59): a search that finds nothing says so, in the chosen language, and only once the API has answered.</summary>
    [Theory]
    [Trait("AC", "AC-13")]
    [Trait("AC", "AC-6")]
    [Trait("Deviation", "DEV-59")]
    [InlineData("en-US", "No tickets found")]
    [InlineData("de-DE", "Keine Tickets gefunden")]
    [InlineData("pt-BR", "Nenhum chamado encontrado")]
    public void A_search_without_a_result_says_so_once_it_is_answered(string culture, string empty)
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        var answer = new TaskCompletionSource<SearchResultsDto>();
        _api.SearchAsync("nothing", Arg.Any<CancellationToken>()).Returns(answer.Task);
        var cut = Render<SearchPage>(parameters => parameters.Add(page => page.PathTerm, "nothing"));
        cut.FindAll(EmptyState).ShouldBeEmpty();

        answer.SetResult(new SearchResultsDto("All projects", []));

        cut.WaitForAssertion(() => Texts(cut, EmptyState).ShouldBe([empty]));
        Texts(cut, ProjectLine).ShouldBe(["All projects"]);
    }

    private static SearchResultDto Found() => new(
        30,
        "Test Ticket K1",
        "Active",
        "Default",
        ["test", "moretest"],
        "Low",
        "Software",
        "Problem",
        "Admin User",
        "Regular User",
        "HelpDesk User",
        new DateTimeOffset(2026, 12, 24, 9, 30, 0, TimeSpan.Zero),
        "Some details\n\n...");

    private static List<string> Texts(IRenderedComponent<SearchPage> cut, string selector) =>
        [.. cut.FindAll(selector).Select(element => string.Join(' ', element.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)))];
}
