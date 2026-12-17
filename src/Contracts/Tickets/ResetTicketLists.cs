namespace Deskizr.Contracts.Tickets;

/// <summary>The API's own command: the signed-in user's lists back to their defaults (the original's <c>/tickets/reset-user-lists</c>).</summary>
public sealed record ResetTicketLists(string UserId, bool IsHelpDeskUser);
