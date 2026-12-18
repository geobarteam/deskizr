namespace Deskizr.Contracts.Tickets;

/// <summary>A list of the menu: its name, as in its address, and the name it shows.</summary>
public sealed record TicketListMenuEntryDto(string ListName, string DisplayName);
