using Deskizr.Application.Shared.Domain;
using LanguageExt;

namespace Deskizr.Application.Tickets.Handlers.DeletePendingAttachment;

/// <summary>A pending file removed from a form (roadmap item P-015).</summary>
public interface IDeletePendingAttachmentHandler
{
    /// <summary>The pending file deleted, or none there; not found for a name that is no plain file name (DEV-35).</summary>
    Task<Either<Error, Unit>> Handle(Contracts.Tickets.DeletePendingAttachment command, CancellationToken cancellationToken);
}
