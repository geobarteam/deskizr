using Deskizr.Contracts.Tickets;
using Microsoft.JSInterop;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>
/// What the upload area's script calls back (<c>wwwroot/js/ticket-file-uploader.js</c>): each file added sent to the API under the form's
/// temporary id, each pending file removed deleted there; false when the API refuses, so the area marks the file failed.
/// </summary>
public sealed class AttachmentUploads(IAttachmentServiceDelegate files, Guid tempId)
{
    [JSInvokable]
    public async Task<bool> UploadAsync(string fileName, byte[] content) =>
        (await files.UploadAsync(new AttachmentUpload(tempId, fileName, content), CancellationToken.None)).Value;

    [JSInvokable]
    public async Task<bool> DeleteAsync(string fileName) =>
        (await files.DeleteAsync(new DeletePendingAttachment(tempId, fileName), CancellationToken.None)).Value;
}
