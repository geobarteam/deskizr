using Deskizr.Application.Users.Domain;
using Shouldly;

namespace Deskizr.Test.Unit.Users;

/// <summary>
/// P-020's rules of a user's account (<c>TicketDesk.Web.Client/Controllers/UserAdministrationController.cs</c>, ASP.NET Identity 2's
/// <c>UserValidator</c> under <c>TicketDeskUserManager.cs:52-56</c>, <c>Models/AccountViewModel.cs:69-76</c>), one row per case.
/// </summary>
public sealed class UserAdministrationTests
{
    private static readonly DateTime s_now = new(2026, 12, 14, 12, 0, 0, DateTimeKind.Utc);

    [Theory]
    [Trait("Item", "P-020")]
    [InlineData("", "a@example.org", false, false, "Name cannot be null or empty.")]
    [InlineData("  ", "a@example.org", false, false, "Name cannot be null or empty.")]
    [InlineData(null, "a@example.org", false, false, "Name cannot be null or empty.")]
    [InlineData("morgan", "", false, false, "Email cannot be null or empty.")]
    [InlineData("morgan", null, false, false, "Email cannot be null or empty.")]
    [InlineData("morgan", "not-an-address", false, true, "Email 'not-an-address' is invalid.")]
    [InlineData("morgan", "a@example.org", true, false, "Name morgan is already taken.")]
    [InlineData("morgan", "a@example.org", false, true, "Email 'a@example.org' is already taken.")]
    [InlineData("morgan", "a@example.org", true, true, "Name morgan is already taken.|Email 'a@example.org' is already taken.")]
    [InlineData("morgan", "a@example.org", false, false, "")]
    public void An_account_is_checked_as_identitys_user_validator_checks_it(string? userName, string? email, bool nameTaken, bool emailTaken, string messages)
    {
        UserAccountRules.Validate(userName, email, nameTaken, emailTaken).ShouldBe(messages.Length == 0 ? [] : messages.Split('|'));
    }

    [Theory]
    [Trait("Item", "P-020")]
    [InlineData(null, false)]
    [InlineData("2026-12-14T12:03:00", true)]
    [InlineData("2026-12-14T11:57:00", false)]
    [InlineData("2026-12-14T12:00:00", false)]
    [InlineData("9999-12-31T23:59:59.997", true)]
    public void The_list_shows_a_lock_while_it_holds_short_of_the_largest_date(string? end, bool locked)
    {
        UserAccountRules.IsLockedOnList(Parse(end), s_now).ShouldBe(locked);
        UserAccountRules.IsLockedOnList(DateTime.MaxValue, s_now).ShouldBeFalse();
    }

    [Theory]
    [Trait("Item", "P-020")]
    [InlineData(null, 0, false, false)]
    [InlineData("2026-12-14T12:03:00", 0, true, false)]
    [InlineData("2026-12-14T11:57:00", 0, false, false)]
    [InlineData("2026-12-14T12:00:00", 0, false, false)]
    [InlineData("9999-12-31T23:59:59.997", 0, true, false)]
    [InlineData("2026-12-14T12:03:00", 1, false, false)]
    [InlineData("2026-12-14T12:03:00", -1, true, false)]
    [InlineData("9999-12-31T23:59:59.997", 1, true, false)]
    public void The_edit_page_reads_the_stored_end_as_local_time(string? end, int offsetHours, bool locked, bool disabled)
    {
        var zone = TimeZoneInfo.CreateCustomTimeZone("test", TimeSpan.FromHours(offsetHours), "test", "test");

        UserAccountRules.OnEditPage(Parse(end), s_now, zone).ShouldBe((locked, disabled));
    }

    [Theory]
    [Trait("Item", "P-020")]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(-1)]
    public void The_edit_page_reads_the_largest_date_as_disabled(int offsetHours)
    {
        var zone = TimeZoneInfo.CreateCustomTimeZone("test", TimeSpan.FromHours(offsetHours), "test", "test");

        UserAccountRules.OnEditPage(DateTime.MaxValue, s_now, zone).ShouldBe((false, true));
    }

    [Theory]
    [Trait("Item", "P-020")]
    [InlineData(null, true, false, false, true)]
    [InlineData(null, true, false, true, false)]
    [InlineData(null, true, true, false, false)]
    [InlineData("2026-12-14T12:03:00", true, true, false, true)]
    [InlineData("2026-12-14T12:03:00", true, false, false, false)]
    [InlineData("2026-12-14T12:03:00", false, false, false, true)]
    [InlineData("9999-12-31T23:59:59.997", true, true, false, true)]
    [InlineData("9999-12-31T23:59:59.997", true, false, true, false)]
    [InlineData("2026-12-14T11:57:00", true, false, false, true)]
    public void A_lock_changes_only_when_the_form_differs_from_the_lock_that_holds(string? end, bool lockoutEnabled, bool locked, bool disabled, bool unchanged)
    {
        var user = new TicketDeskUser { Id = "u", UserName = "u", DisplayName = "U", LockoutEnabled = lockoutEnabled, LockoutEndDateUtc = Parse(end) };

        user.LockoutChanges(locked, disabled, s_now).ShouldBe(!unchanged);
    }

    [Fact]
    [Trait("Item", "P-020")]
    public void A_lock_without_end_counts_as_locked_and_disabled()
    {
        var user = new TicketDeskUser { Id = "u", UserName = "u", DisplayName = "U", LockoutEnabled = true, LockoutEndDateUtc = DateTime.MaxValue };

        user.LockoutChanges(locked: true, disabled: true, s_now).ShouldBeFalse();
        user.LockoutChanges(locked: false, disabled: true, s_now).ShouldBeTrue();
    }

    [Theory]
    [Trait("Item", "P-020")]
    [InlineData(false, false, null)]
    [InlineData(true, false, "2026-12-14T12:05:00")]
    [InlineData(true, true, "9999-12-31T23:59:59.9999999")]
    [InlineData(false, true, "9999-12-31T23:59:59.9999999")]
    public void The_new_end_of_a_lock_follows_the_form(bool locked, bool disabled, string? end)
    {
        UserAccountRules.LockoutEnd(locked, disabled, s_now).ShouldBe(end is null ? null : end.StartsWith("9999", StringComparison.Ordinal) ? DateTime.MaxValue : Parse(end));
    }

    [Theory]
    [Trait("Item", "P-020")]
    [InlineData("TdPendingUsers", "TdPendingUsers,TdHelpDeskUsers", false, "TdPendingUsers", "TdHelpDeskUsers")]
    [InlineData("TdPendingUsers", "TdPendingUsers", false, "", "")]
    [InlineData("TdPendingUsers", "", false, "TdPendingUsers", "")]
    [InlineData("TdAdministrators", "TdInternalUsers", true, "", "TdInternalUsers")]
    [InlineData("TdAdministrators", "", false, "TdAdministrators", "")]
    [InlineData("TdHelpDeskUsers,TdAdministrators", "TdHelpDeskUsers", true, "", "")]
    [InlineData("TdHelpDeskUsers", "TdHelpDeskUsers,NoSuchRole", false, "", "")]
    [InlineData("TdInternalUsers", "TdInternalUsers,TdInternalUsers,TdHelpDeskUsers", false, "", "TdHelpDeskUsers")]
    public void The_roles_change_as_chosen_the_pending_role_dropped_beside_another_and_ones_own_administrator_role_kept(
        string current, string chosen, bool ownAccount, string removed, string added)
    {
        string[] known = ["TdPendingUsers", "TdInternalUsers", "TdHelpDeskUsers", "TdAdministrators"];

        var changes = UserAccountRules.RoleChanges(List(current), List(chosen), ownAccount, known);

        changes.Remove.ShouldBe(List(removed));
        changes.Add.ShouldBe(List(added));
    }

    private static string[] List(string names) => names.Length == 0 ? [] : names.Split(',');

    private static DateTime? Parse(string? end) =>
        end is null ? null : DateTime.Parse(end, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None);
}
