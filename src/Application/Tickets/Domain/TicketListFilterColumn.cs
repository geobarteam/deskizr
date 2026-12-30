namespace Deskizr.Application.Tickets.Domain;

/// <summary>
/// A filter of a list (<c>UserTicketListFilterColumn.cs</c>): the column equals the value, or differs from it when
/// <see cref="UseEqualityComparison"/> is false; a null value matches no value (an unassigned ticket).
/// </summary>
public sealed class TicketListFilterColumn(string columnName)
{
    public string ColumnName { get; } = columnName;

    public bool? UseEqualityComparison { get; set; }

    public string? ColumnValue { get; set; }
}
