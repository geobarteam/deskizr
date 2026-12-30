using System.Globalization;
using Bunit;
using Deskizr.Contracts.Home;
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
    private const string OldMenu = "#mainNav";

    public TicketDeskFrameTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/", ["ticketdesk:HomeEnabled"] = "true" })
            .Build();
        Services.AddClient(configuration);
        Services.AddFakeAuthApi();
        Services.RemoveAll<IHomeApi>();
        Services.AddSingleton(Substitute.For<IHomeApi>());
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    [Trait("AC", "AC-1")]
    public void The_frame_stands_around_an_old_page_with_the_name_the_mark_and_the_old_menu()
    {
        AddFakeSetupApi(ReadyDatabase);
        Services.GetRequiredService<NavigationManager>().NavigateTo("/about");

        var cut = Render<App>();

        cut.WaitForAssertion(() => cut.FindAll($"{Shell} [data-dv-part=main] {OldMenu}").Count.ShouldBe(1));
        cut.FindAll($"{Shell} [data-dv-part=main] article").ShouldNotBeEmpty();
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

        cut.WaitForAssertion(() => cut.FindAll($"{Shell} {OldMenu}").Count.ShouldBe(1));
        cut.FindAll("h1").ShouldBeEmpty();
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

        cut.WaitForAssertion(() => cut.FindAll($"{Shell} {OldMenu}").Count.ShouldBe(1));
        setup.Received(1).GetStateAsync(Arg.Any<CancellationToken>());
    }
}
