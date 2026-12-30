using Microsoft.AspNetCore.Components;
using IndexStrings = Deskizr.Contracts.Localization.Views.TicketCenter.Index;
using ModelStrings = Deskizr.Contracts.Localization.Models.Strings;

namespace Deskizr.Host.TicketDesk.Client.Tickets.Pages;

public sealed partial class TicketCenterPage
{
    /// <summary>The page sizes of the filter bar (<c>FilterBarViewModel.ItemsPerPageSelectList</c>).</summary>
    private static readonly int[] s_pageSizes = [10, 20, 30, 50, 100];

    [Inject]
    private ITicketCenterViewModel ViewModel { get; set; } = default!;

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

    /// <summary>The list's columns: the column each sorts by, its header and its class (<c>_TicketList.cshtml:33-69</c>).</summary>
    private static (string Column, string Text, string? CssClass)[] Columns =>
    [
        ("TicketId", IndexStrings.TicketList_ID, null),
        ("Title", IndexStrings.TicketList_Title, null),
        ("TicketStatus", IndexStrings.TicketList_Status, null),
        ("Owner", IndexStrings.TicketList_Owner, "hidden-xs"),
        ("AssignedTo", IndexStrings.TicketList_Assigned, null),
        ("TicketType", IndexStrings.TicketList_Type, "hidden-sm hidden-xs"),
        ("Category", IndexStrings.TicketList_Category, "hidden-sm hidden-xs"),
        ("Priority", IndexStrings.TicketList_Priority, "hidden-sm hidden-xs"),
        ("TargetDate", IndexStrings.TicketList_Target, null),
        ("DueDate", IndexStrings.TicketList_Due, null),
        ("CreatedDate", IndexStrings.TicketList_Created, "hidden-sm hidden-xs"),
        ("LastUpdateDate", IndexStrings.TicketList_Updated, null),
    ];

    protected override Task OnParametersSetAsync() => ViewModel.LoadAsync(ListName, Page ?? 1, CancellationToken.None);

    private static string SelectClass(bool disabled) => disabled ? "postback disabled form-control" : "postback form-control";

    private Task PageAsync(int page) => ViewModel.PageAsync(page, CancellationToken.None);

    private Task SortAsync(string column, bool isMultiSort) => ViewModel.SortAsync(column, isMultiSort, CancellationToken.None);

    private Task FilterAsync(string? ticketStatus = null, string? owner = null, string? assignedTo = null, string? pageSize = null) =>
        ViewModel.FilterAsync(ticketStatus, owner, assignedTo, pageSize, CancellationToken.None);

    private Task ResetAsync() => ViewModel.ResetAsync(CancellationToken.None);
}
