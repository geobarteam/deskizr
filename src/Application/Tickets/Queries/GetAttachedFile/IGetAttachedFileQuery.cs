using Deskizr.Application.Shared.Domain;
using LanguageExt;

namespace Deskizr.Application.Tickets.Queries.GetAttachedFile;

/// <summary>A file attached to a ticket, to download (roadmap item P-015).</summary>
public interface IGetAttachedFileQuery
{
    /// <summary>The file open to read; not found for a name that is no plain file name (DEV-35) or a file that is not there.</summary>
    Task<Either<Error, Stream>> Execute(Contracts.Tickets.GetAttachedFile query, CancellationToken cancellationToken);
}
