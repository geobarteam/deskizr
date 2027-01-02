using Deskizr.Host.TicketDesk.Client.Tickets;
using Shouldly;

namespace Deskizr.Test.Unit.Tickets;

/// <summary>
/// P-008: the ticket list's pager, as PagedList.Mvc's <c>PagedListPager</c> renders it with its default options (the original's
/// <c>Views/TicketCenter/_TicketList.cshtml:134</c>): no pager without a page, the one page alone for one, at most ten page numbers around the current one, the links to
/// the previous and next page when there are some, to the first and last page and an ellipsis when a page number is left out.
/// Each item is written <c>text&gt;page</c>, a <c>*</c> for the current page, <c>!</c> for an ellipsis.
/// </summary>
public sealed class TicketListPagerTests
{
    [Theory]
    [Trait("Item", "P-008")]
    [InlineData(1, 0, "")]
    [InlineData(1, 1, "1*")]
    [InlineData(1, 2, "1* 2>2 »>2")]
    [InlineData(2, 2, "«>1 1>1 2*")]
    [InlineData(2, 4, "«>1 1>1 2* 3>3 4>4 »>3")]
    [InlineData(1, 10, "1* 2>2 3>3 4>4 5>5 6>6 7>7 8>8 9>9 10>10 »>2")]
    [InlineData(1, 12, "1* 2>2 3>3 4>4 5>5 6>6 7>7 8>8 9>9 10>10 …! »>2 »»>12")]
    [InlineData(6, 12, "«>5 1>1 2>2 3>3 4>4 5>5 6* 7>7 8>8 9>9 10>10 …! »>7 »»>12")]
    [InlineData(8, 20, "««>1 «>7 …! 3>3 4>4 5>5 6>6 7>7 8* 9>9 10>10 11>11 12>12 …! »>9 »»>20")]
    [InlineData(12, 12, "««>1 «>11 …! 3>3 4>4 5>5 6>6 7>7 8>8 9>9 10>10 11>11 12*")]
    [InlineData(3, 2, "«>2 1>1 2>2")]
    public void The_pager_shows_the_pages_around_the_current_one(int page, int pageCount, string expected)
    {
        var items = TicketListPager.Items(page, pageCount);

        string.Join(' ', items.Select(item => item.Text + (item.Ellipsis ? "!" : item.Active ? "*" : $">{item.Page}")))
            .ShouldBe(expected);
    }

    [Fact]
    [Trait("Item", "P-008")]
    public void Each_item_has_the_class_of_its_kind()
    {
        TicketListPager.Items(8, 20).Select(item => item.CssClass).Distinct()
            .ShouldBe(["PagedList-skipToFirst", "PagedList-skipToPrevious", "disabled PagedList-ellipses", null, "active", "PagedList-skipToNext", "PagedList-skipToLast"]);
    }

    /// <summary>Spec DesignSystem, slice 7: what each item is, as a value, and the name a screen reader reads; an ellipsis has none.</summary>
    [Fact]
    [Trait("AC", "AC-11")]
    public void Each_item_says_what_it_is_and_has_a_name_to_read_out()
    {
        TicketListPager.Items(8, 20).Where(item => item.Kind != PagerItemKind.Page).Select(item => $"{item.Text} {item.Kind} {item.Name}")
            .ShouldBe(["«« First First page", "« Previous Previous page", "… Ellipsis ", "8 Current Page 8", "… Ellipsis ", "» Next Next page", "»» Last Last page"]);
        TicketListPager.Items(8, 20).Where(item => item.Kind == PagerItemKind.Page).Select(item => item.Name)
            .ShouldBe(["Page 3", "Page 4", "Page 5", "Page 6", "Page 7", "Page 9", "Page 10", "Page 11", "Page 12"]);
    }
}
