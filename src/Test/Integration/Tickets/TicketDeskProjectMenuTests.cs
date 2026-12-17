using Bunit;
using Bunit.TestDoubles;
using Deskizr.Contracts.Tickets;
using Deskizr.Contracts.Users;
using Deskizr.Host.TicketDesk.Client;
using Deskizr.Host.TicketDesk.Client.Layout;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// P-009: the project menu of the shared layout rendered with bUnit on the client's real registrations (BR-13), only the API clients and
/// the browser faked: the in-process twin of <c>ProjectSelectionParityTests</c> (<c>Views/Shared/_ProjectMenu.cshtml</c>,
/// <c>NavigationController.ChangeProject</c>).
/// </summary>
public sealed class TicketDeskProjectMenuTests : BunitContext
{
    private readonly INavigationApi _api = Substitute.For<INavigationApi>();
    private readonly IAuthApi _auth;

    public TicketDeskProjectMenuTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        _auth = Services.AddFakeAuthApi();
        Services.RemoveAll<INavigationApi>();
        Services.AddSingleton(_api);
        JSInterop.Mode = JSRuntimeMode.Loose;
        _auth.SignedIn(new CurrentUserDto("staff@example.com", "HelpDesk User", [TicketDeskRoles.HelpDeskUsers]));
    }

    [Fact]
    [Trait("Item", "P-009")]
    public void The_menu_names_the_selected_project_and_offers_all_projects_then_each_project()
    {
        _api.GetProjectMenuAsync(Arg.Any<CancellationToken>()).Returns(new ProjectMenuDto(2, [new(1, "Default"), new(2, "NullSoft")]));

        var cut = RenderLayout();

        cut.WaitForAssertion(() => cut.Find("#dropdownMenu1").TextContent.Trim().ShouldBe("NullSoft"));
        cut.FindAll("ul[aria-labelledby='dropdownMenu1'] li a").Select(link => link.TextContent).ShouldBe(["All Projects", "Default", "NullSoft"]);
        cut.FindAll(".dropdown.open:has(#dropdownMenu1)").ShouldBeEmpty();

        cut.Find("#dropdownMenu1").Click();

        cut.FindAll(".dropdown.open:has(#dropdownMenu1)").Count.ShouldBe(1);
    }

    [Fact]
    [Trait("Item", "P-009")]
    public void All_projects_is_named_when_no_project_is_selected()
    {
        _api.GetProjectMenuAsync(Arg.Any<CancellationToken>()).Returns(new ProjectMenuDto(0, [new(1, "Default"), new(2, "NullSoft")]));

        var cut = RenderLayout();

        cut.WaitForAssertion(() => cut.Find("#dropdownMenu1").TextContent.Trim().ShouldBe("All Projects"));
    }

    [Fact]
    [Trait("Item", "P-009")]
    public void Without_projects_to_choose_from_or_when_the_api_fails_there_is_no_menu()
    {
        _api.GetProjectMenuAsync(Arg.Any<CancellationToken>()).Returns(new ProjectMenuDto(0, []));

        var cut = RenderLayout();

        cut.WaitForAssertion(() => _api.Received().GetProjectMenuAsync(Arg.Any<CancellationToken>()));
        cut.Find("#mainNav > .container-fluid").ShouldNotBeNull();
        cut.FindAll("#dropdownMenu1").ShouldBeEmpty();

        _api.GetProjectMenuAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException("down"));
        Services.GetRequiredService<NavigationManager>().NavigateTo("/about");
        cut.Render();

        cut.FindAll("#dropdownMenu1").ShouldBeEmpty();
    }

    [Fact]
    [Trait("Item", "P-009")]
    public void A_project_chosen_is_sent_and_the_page_it_was_chosen_on_loads_again()
    {
        _api.GetProjectMenuAsync(Arg.Any<CancellationToken>()).Returns(new ProjectMenuDto(0, [new(1, "Default"), new(2, "NullSoft")]));
        var navigation = Services.GetRequiredService<BunitNavigationManager>();
        navigation.NavigateTo("/tickets/opentickets");
        var cut = RenderLayout();
        cut.WaitForAssertion(() => cut.FindAll("ul[aria-labelledby='dropdownMenu1'] li a").Count.ShouldBe(3));
        cut.Find("#dropdownMenu1").Click();

        cut.FindAll("ul[aria-labelledby='dropdownMenu1'] li a").Single(link => link.TextContent == "NullSoft").Click();

        cut.WaitForAssertion(() => navigation.History.First().Uri.ShouldBe("http://localhost/tickets/opentickets"));
        _api.Received(1).ChangeProjectAsync(new ChangeProject(2), Arg.Any<CancellationToken>());
        navigation.History.First().Options.ForceLoad.ShouldBeTrue();
        cut.FindAll(".dropdown.open:has(#dropdownMenu1)").ShouldBeEmpty();
    }

    [Fact]
    [Trait("Item", "P-009")]
    public void A_choice_the_api_refuses_shows_the_error_page()
    {
        _api.GetProjectMenuAsync(Arg.Any<CancellationToken>()).Returns(new ProjectMenuDto(0, [new(1, "Default"), new(2, "NullSoft")]));
        _api.ChangeProjectAsync(Arg.Any<ChangeProject>(), Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException("down"));
        var navigation = Services.GetRequiredService<BunitNavigationManager>();
        var cut = RenderLayout();
        cut.WaitForAssertion(() => cut.FindAll("ul[aria-labelledby='dropdownMenu1'] li a").Count.ShouldBe(3));
        var before = navigation.History.Count;

        cut.FindAll("ul[aria-labelledby='dropdownMenu1'] li a")[0].Click();

        cut.WaitForAssertion(() => cut.FindAll(".body-content hgroup h1").ShouldNotBeEmpty());
        navigation.History.Count.ShouldBe(before);
    }

    /// <summary>After the error page of a failed choice, the next page shows as it is (written after the code, for the mutation check).</summary>
    [Fact]
    [Trait("Item", "P-009")]
    public void After_a_failed_choice_the_next_page_shows_again()
    {
        _api.GetProjectMenuAsync(Arg.Any<CancellationToken>()).Returns(new ProjectMenuDto(0, [new(1, "Default"), new(2, "NullSoft")]));
        _api.ChangeProjectAsync(Arg.Any<ChangeProject>(), Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException("down"));
        var cut = Render<MainLayout>(parameters => parameters.Add(layout => layout.Body, (RenderFragment)(builder => builder.AddMarkupContent(0, "<p id=\"page\">page</p>"))));
        cut.WaitForAssertion(() => cut.FindAll("ul[aria-labelledby='dropdownMenu1'] li a").Count.ShouldBe(3));
        cut.FindAll("ul[aria-labelledby='dropdownMenu1'] li a")[1].Click();
        cut.WaitForAssertion(() => cut.FindAll("#page").ShouldBeEmpty());

        Services.GetRequiredService<NavigationManager>().NavigateTo("/about");
        cut.Render();

        cut.WaitForAssertion(() => cut.FindAll("#page").Count.ShouldBe(1));
    }

    private IRenderedComponent<MainLayout> RenderLayout() =>
        Render<MainLayout>(parameters => parameters.Add(layout => layout.Body, (RenderFragment)(_ => { })));
}
