using Deskizr.Contracts.Users;
using Deskizr.Host.TicketDesk.Client.Shared;
using Deskizr.Host.TicketDesk.Client.Users;
using Deskizr.Test.Unit.Users;
using NSubstitute;
using Shouldly;

namespace Deskizr.Test.Unit.Home;

/// <summary>P-001: the navigation's entries, the one of the current page among them, and the footer runs to the local year.</summary>
public sealed class LayoutViewModelTests
{
    /// <summary>
    /// The original's <c>IsActiveRoute(action, controller)</c> (<c>Infrastructure/Extensions/HtmlHelperExtensions.cs:20-26</c>)
    /// on the routes of <c>HomeController</c>, <c>TicketCenterController</c> and <c>TicketController</c>: the entry is active
    /// only on the addresses its action answers, whatever their case, a trailing slash, a query or a fragment.
    /// </summary>
    [Theory]
    [Trait("Item", "P-001")]
    [InlineData(LayoutViewModel.HomeEntry, "", true)]
    [InlineData(LayoutViewModel.HomeEntry, "index", true)]
    [InlineData(LayoutViewModel.HomeEntry, "Index/?x=1#top", true)]
    [InlineData(LayoutViewModel.HomeEntry, "about", false)]
    [InlineData(LayoutViewModel.HomeEntry, "access-denied", false)]
    [InlineData(LayoutViewModel.HomeEntry, "tickets", false)]
    [InlineData(LayoutViewModel.AboutEntry, "about", true)]
    [InlineData(LayoutViewModel.AboutEntry, "ABOUT/", true)]
    [InlineData(LayoutViewModel.AboutEntry, "about/more", false)]
    [InlineData(LayoutViewModel.AboutEntry, "", false)]
    [InlineData(LayoutViewModel.TicketCenterEntry, "tickets", true)]
    [InlineData(LayoutViewModel.TicketCenterEntry, "tickets/opentickets", true)]
    [InlineData(LayoutViewModel.TicketCenterEntry, "tickets/opentickets/2", true)]
    [InlineData(LayoutViewModel.TicketCenterEntry, "tickets/opentickets/two", false)]
    [InlineData(LayoutViewModel.TicketCenterEntry, "tickets/reset-user-lists", false)]
    [InlineData(LayoutViewModel.TicketCenterEntry, "tickets/pageList/mytickets", false)]
    [InlineData(LayoutViewModel.TicketCenterEntry, "tickets/pageList/2", false)]
    [InlineData(LayoutViewModel.TicketCenterEntry, "tickets/filterList", false)]
    [InlineData(LayoutViewModel.TicketCenterEntry, "tickets/sortList/opentickets/1", false)]
    [InlineData(LayoutViewModel.TicketCenterEntry, "tickets/sortList/2", false)]
    [InlineData(LayoutViewModel.TicketCenterEntry, "ticket/new", false)]
    [InlineData(LayoutViewModel.NewTicketEntry, "ticket/new", true)]
    [InlineData(LayoutViewModel.NewTicketEntry, "ticket/12", false)]
    [InlineData(LayoutViewModel.NewTicketEntry, "ticket", false)]
    [InlineData(LayoutViewModel.NewTicketEntry, "tickets", false)]
    [InlineData("an-entry-the-layout-does-not-have", "", false)]
    public void A_menu_entry_is_active_only_on_the_addresses_of_its_action(string entry, string path, bool active)
    {
        LayoutViewModel.IsActive(entry, path).ShouldBe(active);
    }

    /// <summary>The entries of BR-2 per role, a user with several roles included, Home while the home page is on, Settings for an administrator only (DEV-56).</summary>
    [Theory]
    [Trait("AC", "AC-2")]
    [InlineData(true, new string[0], new[] { "Home", "Ticket Center", "New Ticket", "About" })]
    [InlineData(false, new string[0], new[] { "Ticket Center", "New Ticket", "About" })]
    [InlineData(true, new[] { TicketDeskRoles.PendingUsers }, new[] { "Home", "Ticket Center", "New Ticket", "About" })]
    [InlineData(true, new[] { TicketDeskRoles.InternalUsers, TicketDeskRoles.HelpDeskUsers }, new[] { "Home", "Ticket Center", "New Ticket", "About" })]
    [InlineData(true, new[] { TicketDeskRoles.InternalUsers, TicketDeskRoles.Administrators }, new[] { "Home", "Ticket Center", "New Ticket", "Settings", "About" })]
    public void The_navigation_has_the_entries_of_the_user_s_roles(bool homeEnabled, string[] roles, string[] expected)
    {
        var currentUser = Substitute.For<ICurrentUserService>();
        currentUser.User.Returns(new CurrentUserDto("pat@example.com", "Pat Doe", roles));
        var layout = new LayoutViewModel(
            new TicketDeskSettings(homeEnabled), TimeProvider.System, currentUser, Substitute.For<IAuthServiceDelegate>(), new FakeNavigationManager());

        var entries = layout.NavigationEntries(string.Empty);

        entries.Select(entry => entry.Text).ShouldBe(expected);
    }

    [Fact]
    [Trait("Item", "P-001")]
    public void A_missing_path_is_refused_as_an_argument_not_a_null_reference()
    {
        Should.Throw<ArgumentNullException>(() => LayoutViewModel.IsActive(LayoutViewModel.HomeEntry, null!));
    }

    [Fact]
    [Trait("Item", "P-001")]
    public void The_footer_runs_to_the_local_year_not_the_universal_one()
    {
        var time = Substitute.For<TimeProvider>();
        time.GetUtcNow().Returns(new DateTimeOffset(2030, 12, 31, 23, 30, 0, TimeSpan.Zero));
        time.LocalTimeZone.Returns(TimeZoneInfo.CreateCustomTimeZone("UTC+1", TimeSpan.FromHours(1), "UTC+1", "UTC+1"));

        new LayoutViewModel(new TicketDeskSettings(true), time, Substitute.For<ICurrentUserService>(), Substitute.For<IAuthServiceDelegate>(), new FakeNavigationManager()).Year.ShouldBe(2031);
    }
}
