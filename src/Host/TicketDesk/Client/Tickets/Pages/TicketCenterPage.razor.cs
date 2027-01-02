using System.Globalization;
using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client.Shared;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using IndexStrings = Deskizr.Contracts.Localization.Views.TicketCenter.Index;
using ModelStrings = Deskizr.Contracts.Localization.Models.Strings;

namespace Deskizr.Host.TicketDesk.Client.Tickets.Pages;

public sealed partial class TicketCenterPage
{
    /// <summary>The page sizes of the filter bar (<c>FilterBarViewModel.ItemsPerPageSelectList</c>), the largest last.</summary>
    private static readonly int[] s_pageSizes = [10, 20, 30, 50, 100];

    /// <summary>
    /// The reset's question ends by its two buttons, Escape and a click outside. The original's cross, another Cancel,
    /// is left out: MudBlazor puts it where the keyboard does not come.
    /// </summary>
    private static readonly DialogOptions s_question = new() { CloseOnEscapeKey = true, BackdropClick = true };

    private MudMessageBox? _reset;

    /// <summary>True while the filters are unfolded; only a narrow screen folds them.</summary>
    private bool _filtersShown;

    /// <summary>The list and the page last asked for by an address; none before the first.</summary>
    private (string? ListName, int? Page)? _address;

    private bool _focusHeading;

    [Inject]
    private ITicketCenterViewModel ViewModel { get; set; } = default!; // set by the injection

    [Inject]
    private IBrowserDocument Document { get; set; } = default!; // set by the injection

    /// <summary>The list of the address; none, the first list of the user's role.</summary>
    [Parameter]
    public string? ListName { get; set; }

    /// <summary>The page of the address; none, the first.</summary>
    [Parameter]
    public int? Page { get; set; }

    /// <summary>The statuses of the filter bar (<c>FilterBarViewModel.TicketStatusSelectList</c>).</summary>
    private static (string Value, string Text)[] Statuses =>
    [
        ("Any", ModelStrings.TicketStatus_Any),
        ("Open", ModelStrings.TicketStatus_Open),
        ("Active", ModelStrings.TicketStatus_Active),
        ("MoreInfo", ModelStrings.TicketStatus_MoreInfo),
        ("Resolved", ModelStrings.TicketStatus_Resolved),
        ("Closed", ModelStrings.TicketStatus_Closed),
    ];

    /// <summary>The list's columns (<c>_TicketList.cshtml:33-130</c>); a phone shows the number, the title, the status, the assigned user and the last update.</summary>
    private static Column[] Columns =>
    [
        new("TicketId", IndexStrings.TicketList_ID, null, _ => null),
        new("Title", IndexStrings.TicketList_Title, null, _ => null),
        new("TicketStatus", IndexStrings.TicketList_Status, null, ticket => TicketCenterViewModel.StatusName(ticket.TicketStatus)),
        new("Owner", IndexStrings.TicketList_Owner, "from-tablet", ticket => ticket.OwnerName),
        new("AssignedTo", IndexStrings.TicketList_Assigned, null, ticket => ticket.AssignedToName),
        new("TicketType", IndexStrings.TicketList_Type, "from-desktop", ticket => ticket.TicketType),
        new("Category", IndexStrings.TicketList_Category, "from-desktop", ticket => ticket.Category),
        new("Priority", IndexStrings.TicketList_Priority, "from-desktop", ticket => ticket.Priority),
        new("TargetDate", IndexStrings.TicketList_Target, "from-desktop", ticket => Day(ticket.TargetDate)),
        new("DueDate", IndexStrings.TicketList_Due, "from-desktop", ticket => Day(ticket.DueDate)),
        new("CreatedDate", IndexStrings.TicketList_Created, "from-desktop", ticket => DayAndTime(ticket.CreatedDate)),
        new("LastUpdateDate", IndexStrings.TicketList_Updated, null, ticket => DayAndTime(ticket.LastUpdateDate)),
    ];

    // The router's FocusOnNavigate focuses the heading of another page, not of this one under another address: a list chosen in the menu.
    protected override Task OnParametersSetAsync()
    {
        _focusHeading = _address is not null && _address != (ListName, Page);
        _address = (ListName, Page);
        return ViewModel.LoadAsync(ListName, Page ?? 1, CancellationToken.None);
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_focusHeading)
        {
            _focusHeading = false;
            await Document.FocusMainHeadingAsync();
        }
    }

    private static string? Day(DateTimeOffset? date) => date?.Date.ToString("d", CultureInfo.CurrentCulture);

    /// <summary>The day and, on a second line, the time.</summary>
    private static string DayAndTime(DateTimeOffset date) =>
        $"{date.DateTime.ToString("d", CultureInfo.CurrentCulture)}\n{date.DateTime.ToString("t", CultureInfo.CurrentCulture)}";

    /// <summary>The name of the list shown, which names the table.</summary>
    private static string NameOf(TicketListDto list) => list.Lists.FirstOrDefault(entry => entry.ListName == list.ListName)?.DisplayName ?? IndexStrings.Title;

    /// <summary>The filter bar's selects (<c>_FilterBar.cshtml</c>).</summary>
    private Filter[] FiltersOf(TicketListDto list) =>
    [
        new("TicketStatus", IndexStrings.Status, list.Filter.TicketStatus, list.Filter.TicketStatusDisabled, Statuses, value => FilterAsync(ticketStatus: value)),
        new("Owner", IndexStrings.Owner, list.Filter.Owner, list.Filter.OwnerDisabled,
            [("anyone", ModelStrings.AssignedTo_Anyone), .. list.Owners.Select(user => (user.Id, user.DisplayName))], value => FilterAsync(owner: value)),
        new("AssignedTo", IndexStrings.Assigned, list.Filter.AssignedTo, list.Filter.AssignedToDisabled,
            [("anyone", ModelStrings.AssignedTo_Anyone), ("unassigned", ModelStrings.AssignedTo_Unassigned), .. list.AssignedUsers.Select(user => (user.Id, user.DisplayName))],
            value => FilterAsync(assignedTo: value)),
        new("PageSize", IndexStrings.Show, PageSizeValue(list.Filter.PageSize), false, [.. s_pageSizes.Select(PageSizeValue).Select(size => (size, size))], value => FilterAsync(pageSize: value)),
    ];

    private static string PageSizeValue(int size) => size.ToString(CultureInfo.InvariantCulture);

    private void ToggleFilters() => _filtersShown = !_filtersShown;

    private Task PageAsync(int page) => ViewModel.PageAsync(page, CancellationToken.None);

    private Task SortAsync(string column, bool isMultiSort) => ViewModel.SortAsync(column, isMultiSort, CancellationToken.None);

    private Task FilterAsync(string? ticketStatus = null, string? owner = null, string? assignedTo = null, string? pageSize = null) =>
        ViewModel.FilterAsync(ticketStatus, owner, assignedTo, pageSize, CancellationToken.None);

    /// <summary>Asks, and resets on yes: here and not in the dialog, which stands outside the page, so a failure shows the error page.</summary>
    private async Task AskResetAsync()
    {
        if (await _reset!.ShowAsync(s_question) == true) // set by the page's first render, before its button shows
        {
            await ViewModel.ResetAsync(CancellationToken.None);
        }
    }

    /// <summary>A column: the one it sorts by, its title, its class and the text of its cells; the number and the title have markup of their own.</summary>
    private sealed record Column(string Name, string Text, string? Class, Func<TicketListItemDto, string?> Value);

    /// <summary>A select of the filter bar: its choices, each a value the API takes with its text, and what a choice sends.</summary>
    private sealed record Filter(string Id, string Label, string Value, bool Disabled, (string Value, string Text)[] Choices, Func<string?, Task> ChangeAsync)
    {
        public string? TextOf(string? value) => Choices.FirstOrDefault(choice => choice.Value == value).Text;
    }
}
