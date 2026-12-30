namespace Deskizr.Contracts.Tickets;

/// <summary>The API's own command: the new ticket form's post by the signed-in user.</summary>
public sealed record CreateTicket(string UserId, NewTicket Ticket);
