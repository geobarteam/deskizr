namespace Deskizr.Contracts.Tickets;

/// <summary>The API's own command: the signed-in user's watch button on a ticket (the original's <c>/ticket/change-ticket-subscription</c>).</summary>
public sealed record ChangeTicketSubscription(string UserId, int TicketId);
