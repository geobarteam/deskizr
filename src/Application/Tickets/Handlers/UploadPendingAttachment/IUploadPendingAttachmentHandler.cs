using Deskizr.Application.Shared.Domain;
using LanguageExt;

namespace Deskizr.Application.Tickets.Handlers.UploadPendingAttachment;

/// <summary>A file uploaded to a form (roadmap item P-015).</summary>
public interface IUploadPendingAttachmentHandler
{
    /// <summary>The file stored as pending; nothing in demo mode; not found for a name that is no plain file name (DEV-35).</summary>
    Task<Either<Error, Unit>> Handle(Contracts.Tickets.UploadPendingAttachment command, CancellationToken cancellationToken);
}
