namespace Deskizr.Contracts.Tickets;

/// <summary>A column of a list's sort, in the sort's order.</summary>
public sealed record TicketListSortColumnDto(string ColumnName, bool Descending);
