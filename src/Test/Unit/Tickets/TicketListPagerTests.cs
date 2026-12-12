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
}
