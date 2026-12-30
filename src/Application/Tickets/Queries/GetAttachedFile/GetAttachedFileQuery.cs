using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using LanguageExt;

namespace Deskizr.Application.Tickets.Queries.GetAttachedFile;

/// <summary>The original's <c>FileController.GetFile</c> for an attached file (<c>FileController.cs:59-64, 104-108</c>), names checked as DEV-35 says.</summary>
public sealed class GetAttachedFileQuery(IAttachmentStoreGateway store) : IGetAttachedFileQuery
{
    public Task<Either<Error, Stream>> Execute(Contracts.Tickets.GetAttachedFile query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var file = TicketAttachments.IsPlainFileName(query.FileName) ? store.OpenAttachment(query.TicketId, query.FileName) : null;
        return Task.FromResult<Either<Error, Stream>>(file is null ? Error.NotFound($"No file {query.FileName}.") : file);
    }
}
