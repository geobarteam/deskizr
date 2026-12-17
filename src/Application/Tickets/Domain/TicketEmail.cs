using System.Globalization;

namespace Deskizr.Application.Tickets.Domain;

/// <summary>What the ticket e-mail is rendered from (the original's <c>Models/TicketEmail.cs</c>), with the cultures it is written in.</summary>
/// <param name="Ticket">The ticket as its page shows it, its users by their display names.</param>
/// <param name="SiteRootUrl">The client setting <c>DefaultSiteRootUrl</c>, empty when none is set.</param>
/// <param name="IsMultiProject">More than one project: the HTML body names the ticket's project.</param>
/// <param name="ForNewTicket">The new ticket broadcast's mail.</param>
/// <param name="Language">The culture of the request that saved, for the texts.</param>
/// <param name="Formats">The server's own culture, for the dates and times, as the original's background work writes them.</param>
public sealed record TicketEmail(EmailTicket Ticket, string SiteRootUrl, bool IsMultiProject, bool ForNewTicket, CultureInfo Language, CultureInfo Formats);
