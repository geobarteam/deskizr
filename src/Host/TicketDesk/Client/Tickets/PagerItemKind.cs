namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>What an item of the pager is: the number of a page, that of the current one, an arrow, or the mark of page numbers left out.</summary>
public enum PagerItemKind
{
    Page,
    Current,
    First,
    Previous,
    Next,
    Last,
    Ellipsis,
}
