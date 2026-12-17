namespace Deskizr.Contracts.Tickets;

/// <summary>
/// What the ticket center shows of one list (the original's <c>TicketCenterListViewModel</c> with its <c>FilterBarViewModel</c>): the
/// user's lists for the menu, the list's sort and filters, one page of its tickets with the paging, whether the project of each ticket is
/// shown (more than one project), and the users the owner and assigned filters offer.
/// </summary>
public sealed record TicketListDto(
    string ListName,
    TicketListMenuEntryDto[] Lists,
    TicketListSortColumnDto[] SortColumns,
    TicketListFilterDto Filter,
    TicketListItemDto[] Tickets,
    int Page,
    int PageCount,
    int TotalItemCount,
    bool DisplayProjects,
    UserOptionDto[] Owners,
    UserOptionDto[] AssignedUsers);
