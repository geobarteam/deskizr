namespace Deskizr.Contracts.Tickets;

/// <summary>The API's own query: one file attached to a ticket, to download (the original's <c>/file/&lt;id&gt;/&lt;name&gt;</c>).</summary>
public sealed record GetAttachedFile(int TicketId, string FileName);
