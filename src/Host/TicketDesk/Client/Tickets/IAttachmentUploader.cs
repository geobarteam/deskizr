using Microsoft.AspNetCore.Components.Forms;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>
/// The files of a form's upload area (roadmap item P-015, DEV-27), for the component that shows them: each file added is sent to the API at
/// once under the form's temporary id, each pending one removed is deleted there, and an attached one removed is remembered until the form
/// is sent, as the original's <c>Scripts/ticketdesk/ticket-file-uploader.js</c> does.
/// </summary>
public interface IAttachmentUploader
{
    /// <summary>A file came, went or changed its state.</summary>
    event Action? Changed;

    /// <summary>The ticket's attached files first, then those added, in their order.</summary>
    IReadOnlyList<UploadFile> Files { get; }

    /// <summary>The attached files the user removed, their names joined by commas, empty for none.</summary>
    string Removed { get; }

    /// <summary>A new form: its uploads go under <paramref name="tempId"/>; the ticket's attached files are shown when there is a ticket.</summary>
    Task StartAsync(Guid tempId, int? ticketId);

    /// <summary>Sends the file; one the API refuses, or that cannot be read, stays as failed.</summary>
    Task AddAsync(IBrowserFile file);

    /// <summary>Takes the file away; one the API does not let go of stays.</summary>
    Task RemoveAsync(UploadFile file);

    /// <summary>The form is gone, and its files with it.</summary>
    void Stop();
}
