using Deskizr.Host.TicketDesk.Client.Shared;
using NSubstitute;
using Shouldly;

namespace Deskizr.Test.Unit.Home;

/// <summary>P-001: the layout's menus open one at a time, as Bootstrap's dropdowns do in the original, and the footer runs to the local year.</summary>
public sealed class LayoutViewModelTests
{
    private readonly LayoutViewModel layout = new(new TicketDeskSettings(HomeEnabled: true, RegisterEnabled: false), TimeProvider.System);

    [Fact]
    [Trait("Item", "P-001")]
    public void A_menu_opens_on_its_toggle_and_closes_on_the_next()
    {
        layout.Toggle(LayoutViewModel.AccountMenu);
        layout.IsOpen(LayoutViewModel.AccountMenu).ShouldBeTrue();

        layout.Toggle(LayoutViewModel.AccountMenu);
        layout.IsOpen(LayoutViewModel.AccountMenu).ShouldBeFalse();
    }

    [Fact]
    [Trait("Item", "P-001")]
    public void Opening_a_menu_closes_the_one_that_was_open()
    {
        layout.Toggle(LayoutViewModel.AccountMenu);

        layout.Toggle(LayoutViewModel.LanguageMenu);

        layout.IsOpen(LayoutViewModel.LanguageMenu).ShouldBeTrue();
        layout.IsOpen(LayoutViewModel.AccountMenu).ShouldBeFalse();
    }

    [Fact]
    [Trait("Item", "P-001")]
    public void A_link_closes_every_menu_and_the_small_screen_menu()
    {
        layout.ToggleExpanded();
        layout.Toggle(LayoutViewModel.SettingsMenu);
        layout.Expanded.ShouldBeTrue();

        layout.CloseAll();

        layout.IsOpen(LayoutViewModel.SettingsMenu).ShouldBeFalse();
        layout.Expanded.ShouldBeFalse();
    }

    [Fact]
    [Trait("Item", "P-001")]
    public void The_small_screen_menu_collapses_on_its_second_toggle()
    {
        layout.ToggleExpanded();
        layout.ToggleExpanded();

        layout.Expanded.ShouldBeFalse();
    }

    [Fact]
    [Trait("Item", "P-001")]
    public void The_footer_runs_to_the_local_year_not_the_universal_one()
    {
        var time = Substitute.For<TimeProvider>();
        time.GetUtcNow().Returns(new DateTimeOffset(2030, 12, 31, 23, 30, 0, TimeSpan.Zero));
        time.LocalTimeZone.Returns(TimeZoneInfo.CreateCustomTimeZone("UTC+1", TimeSpan.FromHours(1), "UTC+1", "UTC+1"));

        new LayoutViewModel(new TicketDeskSettings(true, false), time).Year.ShouldBe(2031);
    }
}
