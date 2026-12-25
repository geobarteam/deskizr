using Deskizr.Application.Shared.Domain;
using LanguageExt;

namespace Deskizr.Application.Tickets.Handlers.RemoveSearchIndex;

/// <summary>The search index removed (roadmap item P-017).</summary>
public interface IRemoveSearchIndexHandler
{
    /// <summary>Every entry of the index removed; a search fails until the index is populated or a ticket saved.</summary>
    Task<Either<Error, Unit>> Handle(Contracts.Tickets.RemoveSearchIndex command, CancellationToken cancellationToken);
}
