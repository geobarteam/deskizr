namespace Deskizr.Contracts.Tickets;

/// <summary>An activity the user may use on the ticket: its name (<c>AddComment</c>, <c>TakeOver</c>…) and the label of its button.</summary>
public sealed record TicketActivityDto(string Name, string DisplayName);
