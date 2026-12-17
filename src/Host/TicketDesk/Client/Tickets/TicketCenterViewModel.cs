using System.Globalization;
using Deskizr.Contracts.Tickets;
using Microsoft.AspNetCore.Components;
using DomainStrings = Deskizr.Contracts.Localization.Domain.Strings;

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

public sealed class TicketCenterViewModel(ITicketsServiceDelegate tickets, NavigationManager navigation) : ITicketCenterViewModel
{
    /// <summary>The filter bar last posted on this list.</summary>
    private FilterTicketList? _posted;

    /// <summary>The number of calls made for the list, the last one's answer the one shown.</summary>
    private int _calls;

    public TicketListDto? List { get; private set; }

    public IReadOnlyList<PagerItem> Pager => TicketListPager.Items(Shown.Page, Shown.PageCount);

    public bool ConfirmingReset { get; private set; }

    public bool FilterBarExpanded { get; private set; }

    public Task LoadAsync(string? listName, int page, CancellationToken cancellationToken)
    {
        ConfirmingReset = false;
        _posted = null;
        return ShowAsync(tickets.GetTicketListAsync(listName, page, cancellationToken));
    }

    public Task PageAsync(int page, CancellationToken cancellationToken) =>
        ShowAsync(tickets.GetTicketListAsync(Shown.ListName, page, cancellationToken));

    public Task SortAsync(string columnName, bool isMultiSort, CancellationToken cancellationToken) =>
        ShowAsync(tickets.SortTicketListAsync(new SortTicketList(Shown.ListName, Shown.Page, columnName, isMultiSort), cancellationToken));

    public async Task FilterAsync(string? ticketStatus, string? owner, string? assignedTo, string? pageSize, CancellationToken cancellationToken)
    {
        // The bar as its selects show it: what was posted last, while its answer may still be on its way, or else the list's filters.
        var shown = _posted ?? new FilterTicketList(Shown.ListName, Shown.Filter.PageSize, Shown.Filter.TicketStatus, Shown.Filter.Owner, Shown.Filter.AssignedTo);
        var command = new FilterTicketList(
            shown.ListName,
            pageSize is null ? shown.PageSize : int.Parse(pageSize, CultureInfo.InvariantCulture),
            ticketStatus ?? shown.TicketStatus,
            owner ?? shown.Owner,
            assignedTo ?? shown.AssignedTo);
        _posted = command;
        await ShowAsync(tickets.FilterTicketListAsync(command, cancellationToken));
    }

    public void OpenReset() => ConfirmingReset = true;

    public void CloseReset() => ConfirmingReset = false;

    public async Task ResetAsync(CancellationToken cancellationToken)
    {
        Value(await tickets.ResetTicketListsAsync(cancellationToken));
        ConfirmingReset = false;
        navigation.NavigateTo("/tickets");
    }

    public void ToggleFilterBar() => FilterBarExpanded = !FilterBarExpanded;

    public void OpenTicket(int ticketId) => navigation.NavigateTo($"/ticket/{ticketId}");

    /// <summary>The name a status shows (its <c>Display</c> attribute, <c>TicketDesk.Domain/Model/TicketStatus.cs</c>).</summary>
    public static string StatusName(string status) =>
        DomainStrings.ResourceManager.GetString("TicketStatus" + status, DomainStrings.Culture) ?? status;

    /// <summary>A row's class: due today or overdue (<c>_TicketList.cshtml:76</c>).</summary>
    public static string RowClass(TicketListItemDto ticket)
    {
        ArgumentNullException.ThrowIfNull(ticket);
        return ticket.IsDue ? "clickable due" : ticket.IsOverDue ? "clickable overdue" : "clickable";
    }

    /// <summary>The list shown: the page offers the pager, a sort or a filter only once a list came.</summary>
    private TicketListDto Shown => List!;

    /// <summary>The list a call answers, shown only when no later call was made meanwhile, so an answer that comes late never hides a newer one.</summary>
    private async Task ShowAsync(Task<Shared.Services.ServiceResult<TicketListDto>> call)
    {
        var number = ++_calls;
        var list = Value(await call);
        if (number == _calls)
        {
            List = list;
        }
    }

    private static T Value<T>(Shared.Services.ServiceResult<T> result) =>
        result.Error is null ? result.Value! : throw new InvalidOperationException(result.Error);
}
