namespace Deskizr.Application.Tickets.Domain;

/// <summary>The search's rules (roadmap item P-016).</summary>
public static class TicketSearch
{
    /// <summary>The most tickets a search answers (<c>LuceneSearchLocatorProvider</c>'s collector of 20).</summary>
    public const int MaxResults = 20;

    /// <summary>The details a result shows before they are cut (<c>Views/Search/Index.cshtml:96</c>).</summary>
    private const int DetailsLength = 100;

    /// <summary>
    /// A ticket as the index takes it (<c>TicketExtensions.ToSeachIndexItems</c>, <c>TicketExtensions.cs:34-48</c>): its tags from its tag
    /// list, and the comments of its events that have one.
    /// </summary>
    public static SearchIndexItem IndexItem(Ticket ticket)
    {
        ArgumentNullException.ThrowIfNull(ticket);
        return new SearchIndexItem(
            ticket.TicketId,
            ticket.ProjectId,
            ticket.Title,
            ticket.Details,
            string.IsNullOrEmpty(ticket.TagList) ? [] : ticket.TagList.Split(','),
            [.. ticket.TicketEvents.Where(ticketEvent => !string.IsNullOrEmpty(ticketEvent.Comment)).Select(ticketEvent => ticketEvent.Comment!)]);
    }

    /// <summary>
    /// A result's details as the search page writes them (<c>Views/Search/Index.cshtml:92-98</c>): the details' HTML without its tags, and
    /// when longer than 100 characters its first 100, a blank line and "...".
    /// </summary>
    public static string DetailsText(string html)
    {
        var text = s_markup.Replace(html, string.Empty);
        return text.Length > DetailsLength ? string.Concat(text.AsSpan(0, DetailsLength), "\n\n...") : text;
    }

    /// <summary>The view's <c>&lt;(.|\n)*?&gt;</c>: a tag, over lines too (a plain expression: a generated one puts its types outside the module's folders, BR-5).</summary>
    private static readonly System.Text.RegularExpressions.Regex s_markup = new("<(.|\n)*?>", System.Text.RegularExpressions.RegexOptions.None, TimeSpan.FromSeconds(1));
}
