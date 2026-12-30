namespace Deskizr.Application.Tickets.Domain;

/// <summary>
/// The culture of the server's own thread, in which the original's background work writes the dates of a ticket's e-mail. Nothing a user
/// types is read in it (DEV-54).
/// </summary>
public sealed record ServerCultureSetting(System.Globalization.CultureInfo Culture);
