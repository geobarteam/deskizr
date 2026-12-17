namespace Deskizr.Application.Tickets.Domain;

/// <summary>
/// The culture of the server's own thread, which the original's model binding reads a posted number in (MVC binds an action's parameters
/// before its localization filter sets the visitor's culture): Edit's durations (P-013).
/// </summary>
public sealed record ServerCultureSetting(System.Globalization.CultureInfo Culture);
