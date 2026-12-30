namespace Deskizr.Contracts.Tickets;

/// <summary>
/// A click on a column's header (the original's <c>/tickets/sortList</c>): with <paramref name="IsMultiSort"/> (a shift+click) the column
/// is added to the sort or taken out of it, otherwise it becomes the only sort or its direction flips. <paramref name="Page"/> is the page
/// shown after it.
/// </summary>
public sealed record SortTicketList(string ListName, int Page, string ColumnName, bool IsMultiSort);
