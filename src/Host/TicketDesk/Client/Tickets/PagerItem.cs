namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>An item of the pager: its text, the page it opens (none for the current page and an ellipsis) and its class.</summary>
public sealed record PagerItem(string Text, int? Page, string? CssClass)
{
    public bool Active => CssClass == "active";

    public bool Ellipsis => Page is null && !Active;
}
