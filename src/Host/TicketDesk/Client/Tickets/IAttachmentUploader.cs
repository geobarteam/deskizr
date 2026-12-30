namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>
/// A form's upload area in the browser (roadmap item P-015, DEV-27): the original's dropzone (<c>Scripts/ticketdesk/ticket-file-uploader.js</c>)
/// kept through JavaScript interop, uploading through the API with the session in place of its own post to <c>/file/upload</c>.
/// </summary>
public interface IAttachmentUploader
{
    /// <summary>Starts the area on the form's <c>#attachmentsDropZone</c>, its uploads under <paramref name="tempId"/>, showing the ticket's attached files when there is a ticket.</summary>
    Task StartAsync(Guid tempId, int? ticketId);

    /// <summary>The attached files the user removed, their names joined by commas, empty for none.</summary>
    Task<string> ReadRemovedAsync();

    /// <summary>Takes the area off the form, which the page then removes.</summary>
    Task StopAsync();
}
