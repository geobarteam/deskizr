using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using LanguageExt;

namespace Deskizr.Application.Tickets.Handlers.UploadPendingAttachment;

/// <summary>A file uploaded to a form (roadmap item P-015).</summary>
public interface IUploadPendingAttachmentHandler
{
    /// <summary>The file stored as pending; nothing in demo mode; not found for a name that is no plain file name (DEV-35).</summary>
    Task<Either<Error, Unit>> Handle(Contracts.Tickets.UploadPendingAttachment command, CancellationToken cancellationToken);
}

/// <summary>
/// The original's <c>FileController.Upload</c> (<c>FileController.cs:30-48</c>): in demo mode it answers and stores nothing; otherwise the
/// file is stored under the form's temporary id (<c>TicketDeskFileStore.SaveAttachmentAsync</c>, pending), replacing one of the same name.
/// </summary>
public sealed class UploadPendingAttachmentHandler(IAttachmentStoreGateway store) : IUploadPendingAttachmentHandler
{
    public async Task<Either<Error, Unit>> Handle(Contracts.Tickets.UploadPendingAttachment command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var upload = command.Upload;
        if (!TicketAttachments.IsPlainFileName(upload.FileName))
        {
            return Error.NotFound($"No file {upload.FileName}.");
        }

        if (!command.DemoMode)
        {
            await store.SavePendingAsync(upload.TempId, upload.FileName, upload.Content, cancellationToken);
        }

        return Unit.Default;
    }
}
