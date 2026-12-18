namespace Deskizr.Application.Tickets.Domain;

/// <summary>A column of a list's sort (<c>UserTicketListSortColumn.cs</c>).</summary>
public sealed record TicketListSortColumn(string ColumnName, ColumnSortDirection SortDirection);
