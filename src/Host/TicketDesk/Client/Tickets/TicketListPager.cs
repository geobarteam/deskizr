using System.Globalization;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>
/// The pager of a ticket list (roadmap item P-008): PagedList.Mvc's <c>PagedListPager</c> with its default options, as the original's
/// <c>Views/TicketCenter/_TicketList.cshtml:134</c> renders it, as the original runs (the parity review, 2026-12-12): nothing without a
/// page, the one page alone for a list of one page; at most ten page numbers, from five before
/// the current page; the previous and next page when there is one; the first and last page, and an ellipsis, on the side where page
/// numbers are left out.
/// </summary>
public static class TicketListPager
{
    private const int MaximumPageNumbers = 10;

    public static IReadOnlyList<PagerItem> Items(int page, int pageCount)
    {
        if (pageCount < 1)
        {
            return [];
        }

        var first = 1;
        var last = pageCount;
        var count = pageCount;
        if (pageCount > MaximumPageNumbers)
        {
            first = Math.Max(1, page - (MaximumPageNumbers / 2));
            count = MaximumPageNumbers;
            last = first + count - 1;
            if (last > pageCount)
            {
                first = pageCount - MaximumPageNumbers + 1;
            }
        }

        var items = new List<PagerItem>();
        if (first > 1)
        {
            items.Add(new PagerItem("««", 1, PagerItemKind.First));
        }

        if (page > 1)
        {
            items.Add(new PagerItem("«", page - 1, PagerItemKind.Previous));
        }

        if (first > 1)
        {
            items.Add(new PagerItem("…", null, PagerItemKind.Ellipsis));
        }

        items.AddRange(Enumerable.Range(first, count).Select(number =>
            number == page
                ? new PagerItem(number.ToString(CultureInfo.InvariantCulture), null, PagerItemKind.Current)
                : new PagerItem(number.ToString(CultureInfo.InvariantCulture), number, PagerItemKind.Page)));

        if (last < pageCount)
        {
            items.Add(new PagerItem("…", null, PagerItemKind.Ellipsis));
        }

        if (page < pageCount)
        {
            items.Add(new PagerItem("»", page + 1, PagerItemKind.Next));
        }

        if (last < pageCount)
        {
            items.Add(new PagerItem("»»", pageCount, PagerItemKind.Last));
        }

        return items;
    }
}
