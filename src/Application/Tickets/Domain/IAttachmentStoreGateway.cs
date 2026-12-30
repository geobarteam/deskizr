namespace Deskizr.Application.Tickets.Domain;

/// <summary>
/// The files attached to tickets (the original's <c>TicketDeskFileStore</c> on its file system): a ticket's files in its own folder, the
/// files uploaded to a form pending under the form's temporary id until the ticket is saved. Every file name is a plain one
/// (<see cref="TicketAttachments.IsPlainFileName"/>), checked by the caller.
/// </summary>
public interface IAttachmentStoreGateway
{
    /// <summary>The names of the files attached to the ticket, none when it has none.</summary>
    IReadOnlyList<string> ListAttachments(int ticketId);

    /// <summary>The files attached to the ticket with their sizes, by name.</summary>
    IReadOnlyList<(string Name, long Size)> ListAttachmentSizes(int ticketId);

    /// <summary>The file attached to the ticket, open to read, or null when there is none.</summary>
    Stream? OpenAttachment(int ticketId, string fileName);

    /// <summary>Stores the file as pending under the form's temporary id, replacing one of the same name.</summary>
    Task SavePendingAsync(Guid tempId, string fileName, byte[] content, CancellationToken cancellationToken);

    /// <summary>Deletes the pending file, when there is one.</summary>
    void DeletePending(Guid tempId, string fileName);

    /// <summary>Deletes the file attached to the ticket, when there is one.</summary>
    void DeleteAttachment(int ticketId, string fileName);

    /// <summary>
    /// Moves every pending file of the form to the ticket's folder, under a free name (<see cref="TicketAttachments.FreeName"/>); answers the
    /// names they were uploaded under.
    /// </summary>
    IReadOnlyList<string> CommitPending(Guid tempId, int ticketId);
}
