using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Contracts.Tickets;
using LanguageExt;

namespace Deskizr.Application.Tickets.Queries.GetAttachmentsInfo;

/// <summary>The files attached to a ticket, for the upload area of Edit Attachments (roadmap item P-015).</summary>
public interface IGetAttachmentsInfoQuery
{
    /// <summary>The ticket's files by name with their sizes, none for a ticket without files.</summary>
    Task<Either<Error, AttachmentFileDto[]>> Execute(Contracts.Tickets.GetAttachmentsInfo query, CancellationToken cancellationToken);
}

/// <summary>The original's <c>FileController.GetAttachmentsInfo</c> with an id (<c>FileController.cs:66-96</c>), the attached files' part; the pending files are not asked for (DEV-34).</summary>
public sealed class GetAttachmentsInfoQuery(IAttachmentStoreGateway store) : IGetAttachmentsInfoQuery
{
    public Task<Either<Error, AttachmentFileDto[]>> Execute(Contracts.Tickets.GetAttachmentsInfo query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        return Task.FromResult<Either<Error, AttachmentFileDto[]>>(store.ListAttachmentSizes(query.TicketId).Select(file => new AttachmentFileDto(file.Name, file.Size)).ToArray());
    }
}
