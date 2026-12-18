using Deskizr.Application.Tickets.Domain;
using Shouldly;

namespace Deskizr.Test.Unit.Tickets;

/// <summary>
/// P-008: the rules of a user's list settings the API tests do not reach (<c>UserTicketListFilterColumnExtensions.cs</c>,
/// <c>FilterBarViewModel.cs</c>, <c>UserTicketListSettingsCollection.Serialized</c>).
/// </summary>
public sealed class TicketListSettingTests
{
    [Fact]
    [Trait("Item", "P-008")]
    public void No_status_leaves_the_status_filter_and_a_status_after_any_adds_it_again()
    {
        var unassigned = UserSetting.Named(TicketListSetting.Defaults("me", isHelpDeskUser: true), TicketListSetting.Unassigned)!;

        unassigned.ModifyFilterSettings(20, null, null, null);
        var kept = unassigned.SelectedTicketStatus;
        unassigned.ModifyFilterSettings(20, "Any", null, null);
        var removed = unassigned.SelectedTicketStatus;
        unassigned.ModifyFilterSettings(20, "Active", null, null);

        (kept, removed, unassigned.SelectedTicketStatus).ShouldBe(("Open", "Any", "Active"));
        unassigned.FilterColumns.Count(filter => filter.ColumnName == "TicketStatus").ShouldBe(1);
    }

    [Fact]
    [Trait("Item", "P-008")]
    public void A_status_or_owner_filter_without_a_value_shows_none_selected()
    {
        var list = new TicketListSetting
        {
            ListName = "custom",
            FilterColumns = [new TicketListFilterColumn("TicketStatus") { UseEqualityComparison = true }, new TicketListFilterColumn("Owner")],
        };

        (list.SelectedTicketStatus, list.SelectedOwner).ShouldBe((string.Empty, string.Empty));
    }

    [Theory]
    [Trait("Item", "P-008")]
    [InlineData("not json")]
    [InlineData("""[{"ListName":"mytickets"}]""")]
    [InlineData("""[{"ListName":"mytickets","ListMenuDisplayOrder":"first"}]""")]
    public void Settings_that_cannot_be_read_give_the_default_lists(string json)
    {
        var setting = new UserSetting { UserId = "me", ListSettingsJson = json };

        setting.Lists(isHelpDeskUser: false).Select(list => list.ListName).ShouldBe(["mytickets", "opentickets", "historytickets"]);
    }

    [Fact]
    [Trait("Item", "P-008")]
    public void Kept_lists_are_read_back_as_they_were()
    {
        var setting = new UserSetting { UserId = "me" };
        var lists = setting.Lists(isHelpDeskUser: false);
        var open = UserSetting.Named(lists, "OpenTickets")!;
        open.ChangeSort("Title", isMultiSort: true);
        open.ModifyFilterSettings(50, null, "someone", "unassigned");

        setting.Keep(lists);
        var read = UserSetting.Named(setting.Lists(isHelpDeskUser: false), TicketListSetting.OpenTickets)!;

        (read.ItemsPerPage, read.SelectedTicketStatus, read.SelectedOwner, read.SelectedAssignedTo).ShouldBe((50, "Open", "someone", "unassigned"));
        read.SortColumns.Last().ShouldBe(new TicketListSortColumn("Title", ColumnSortDirection.Ascending));
        read.DisabledFilterColumnNames.ShouldBe(["TicketStatus"]);
        read.ListMenuDisplayOrder.ShouldBe(1);
    }
}
