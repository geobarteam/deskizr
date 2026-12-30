using Refit;

namespace Deskizr.Contracts.Tickets;

/// <summary>The attachments' API for the ticket users (roadmap item P-015): the route equals the controller's.</summary>
public interface IFileApi
{
    /// <summary>Stores the file as pending under the form's temporary id; nothing in demo mode.</summary>
    [Post("/api/file/upload")]
    Task UploadAsync([Body] AttachmentUpload upload, CancellationToken cancellationToken);

    /// <summary>Removes a pending file of the form.</summary>
    [Post("/api/file/delete")]
    Task DeleteAsync([Body] DeletePendingAttachment removal, CancellationToken cancellationToken);

    /// <summary>The files attached to the ticket.</summary>
    [Get("/api/file/get-attachments-info")]
    Task<AttachmentInfoDto[]> GetAttachmentsInfoAsync(int id, CancellationToken cancellationToken);
}
