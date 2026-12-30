using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client.Shared.Services;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>The attachments' calls to the API (roadmap item P-015), each answering a result in place of an exception.</summary>
public interface IAttachmentServiceDelegate
{
    /// <summary>The file stored as pending under the form's temporary id: true; false, with the message, when the API refuses it.</summary>
    Task<ServiceResult<bool>> UploadAsync(AttachmentUpload upload, CancellationToken cancellationToken);

    /// <summary>The pending file removed: true; false, with the message, when the API refuses it.</summary>
    Task<ServiceResult<bool>> DeleteAsync(DeletePendingAttachment removal, CancellationToken cancellationToken);

    /// <summary>The files attached to the ticket, each address the API's own.</summary>
    Task<ServiceResult<AttachmentInfoDto[]>> GetAttachmentsInfoAsync(int ticketId, CancellationToken cancellationToken);

    /// <summary>Where a file attached to the ticket downloads from: the API, called with the session cookie (DEV-27).</summary>
    string FileAddress(int ticketId, string fileName);
}
