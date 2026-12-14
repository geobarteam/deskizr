using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using LanguageExt;

namespace Deskizr.Application.Tickets.Handlers.DeletePendingAttachment;

/// <summary>A pending file removed from a form (roadmap item P-015).</summary>
public interface IDeletePendingAttachmentHandler
{
    /// <summary>The pending file deleted, or none there; not found for a name that is no plain file name (DEV-35).</summary>
    Task<Either<Error, Unit>> Handle(Contracts.Tickets.DeletePendingAttachment command, CancellationToken cancellationToken);
}

/// <summary>
/// The original's <c>FileController.Delete</c> (<c>FileController.cs:50-57</c>): only a pending file of the form is ever deleted this way,
/// and a file that is not there is no error (<c>TicketDeskFileStore.DeleteAttachment</c>).
/// </summary>
public sealed class DeletePendingAttachmentHandler(IAttachmentStoreGateway store) : IDeletePendingAttachmentHandler
{
    public Task<Either<Error, Unit>> Handle(Contracts.Tickets.DeletePendingAttachment command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (!TicketAttachments.IsPlainFileName(command.FileName))
        {
            return Task.FromResult<Either<Error, Unit>>(Error.NotFound($"No file {command.FileName}."));
        }

        store.DeletePending(command.TempId, command.FileName);
        return Task.FromResult<Either<Error, Unit>>(Unit.Default);
    }
}
