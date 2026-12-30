namespace Deskizr.Contracts.Tickets;

/// <summary>The API's own query: the files attached to a ticket (the original's <c>/file/get-attachments-info</c> with an id).</summary>
public sealed record GetAttachmentsInfo(int TicketId);
