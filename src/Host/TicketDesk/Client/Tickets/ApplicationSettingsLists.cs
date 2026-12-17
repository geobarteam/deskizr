namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>What the select2 lists hold: the three select lists and the names of the default new user roles, each in its order.</summary>
public sealed record ApplicationSettingsLists(string[] TicketTypes, string[] Categories, string[] Priorities, string[] DefaultRoles);
