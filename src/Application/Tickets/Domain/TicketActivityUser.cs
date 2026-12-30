namespace Deskizr.Application.Tickets.Domain;

/// <summary>Who performs an activity: the user and the user's role.</summary>
public sealed record TicketActivityUser(string Id, bool IsAdministrator, bool IsHelpDeskUser);
