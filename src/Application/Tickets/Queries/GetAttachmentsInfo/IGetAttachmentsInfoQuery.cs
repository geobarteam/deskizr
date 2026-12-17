using Deskizr.Application.Shared.Domain;
using Deskizr.Contracts.Tickets;
using LanguageExt;

namespace Deskizr.Application.Tickets.Queries.GetAttachmentsInfo;

/// <summary>The files attached to a ticket, for the upload area of Edit Attachments (roadmap item P-015).</summary>
public interface IGetAttachmentsInfoQuery
{
    /// <summary>The ticket's files by name with their sizes, none for a ticket without files.</summary>
    Task<Either<Error, AttachmentFileDto[]>> Execute(Contracts.Tickets.GetAttachmentsInfo query, CancellationToken cancellationToken);
}
