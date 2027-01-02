using Deskizr.Contracts.Localization.DesignSystem;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>An item of the pager: its text, the page it opens (none for the current page and an ellipsis) and what it is.</summary>
public sealed record PagerItem(string Text, int? Page, PagerItemKind Kind)
{
    public bool Active => Kind == PagerItemKind.Current;

    public bool Ellipsis => Kind == PagerItemKind.Ellipsis;

    /// <summary>What a screen reader reads, in the chosen language; none for an ellipsis.</summary>
    public string? Name => Kind switch
    {
        PagerItemKind.First => Strings.PagerFirst,
        PagerItemKind.Previous => Strings.PagerPrevious,
        PagerItemKind.Next => Strings.PagerNext,
        PagerItemKind.Last => Strings.PagerLast,
        PagerItemKind.Ellipsis => null,
        _ => Strings.PagerPage.Replace("{0}", Text, StringComparison.Ordinal),
    };

    /// <summary>The class of the original's pager, for the users page until slice 15 of the spec DesignSystem converts it.</summary>
    public string? CssClass => Kind switch
    {
        PagerItemKind.First => "PagedList-skipToFirst",
        PagerItemKind.Previous => "PagedList-skipToPrevious",
        PagerItemKind.Next => "PagedList-skipToNext",
        PagerItemKind.Last => "PagedList-skipToLast",
        PagerItemKind.Ellipsis => "disabled PagedList-ellipses",
        PagerItemKind.Current => "active",
        _ => null,
    };
}
