using Deskizr.Contracts.Tickets;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>
/// The ticket center (the original's <c>TicketCenterController</c>, <c>Views/TicketCenter/</c> and <c>Scripts/ticketdesk/ticketcenter.js</c>):
/// one of the user's lists, its pages, its sort and its filters changed in place, and the reset of every list after a confirmation.
/// A failure of the API shows the error page, as the original's failing action does.
/// </summary>
public interface ITicketCenterViewModel
{
    /// <summary>The list shown, or null before it came.</summary>
    TicketListDto? List { get; }

    /// <summary>The pager of the list shown; asked only once a list came.</summary>
    IReadOnlyList<PagerItem> Pager { get; }

    /// <summary>True while the reset's confirmation is open.</summary>
    bool ConfirmingReset { get; }

    /// <summary>True while the filter bar is unfolded on a narrow screen.</summary>
    bool FilterBarExpanded { get; }

    /// <summary>A page of a list by the page's address; no list name, the first list of the user's role.</summary>
    Task LoadAsync(string? listName, int page, CancellationToken cancellationToken);

    /// <summary>Another page of the list shown, in place (the pager's Ajax link).</summary>
    Task PageAsync(int page, CancellationToken cancellationToken);

    /// <summary>A header's click; with shift held, a multi-sort.</summary>
    Task SortAsync(string columnName, bool isMultiSort, CancellationToken cancellationToken);

    /// <summary>A filter bar's select changed: the bar is posted with the new value of that select and the others as shown.</summary>
    Task FilterAsync(string? ticketStatus, string? owner, string? assignedTo, string? pageSize, CancellationToken cancellationToken);

    void OpenReset();

    void CloseReset();

    /// <summary>The reset's confirmation: every list back to its defaults, then the ticket center.</summary>
    Task ResetAsync(CancellationToken cancellationToken);

    void ToggleFilterBar();

    /// <summary>The ticket's page, a row's click (the original's clickable rows).</summary>
    void OpenTicket(int ticketId);
}
