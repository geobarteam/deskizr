using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using LanguageExt;

namespace Deskizr.Application.Tickets.Handlers.RemoveSearchIndex;

/// <summary>The search index removed (roadmap item P-017).</summary>
public interface IRemoveSearchIndexHandler
{
    /// <summary>Every entry of the index removed; a search fails until the index is populated or a ticket saved.</summary>
    Task<Either<Error, Unit>> Handle(Contracts.Tickets.RemoveSearchIndex command, CancellationToken cancellationToken);
}

/// <summary>The original's <c>SearchManagerController.RemoveIndex</c> (<c>LuceneIndexProvider.RemoveIndexAsync</c>, its files deleted).</summary>
public sealed class RemoveSearchIndexHandler(ISearchIndexGateway index) : IRemoveSearchIndexHandler
{
    public Task<Either<Error, Unit>> Handle(Contracts.Tickets.RemoveSearchIndex command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        index.Remove();
        return Task.FromResult<Either<Error, Unit>>(Unit.Default);
    }
}
