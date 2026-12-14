using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using LanguageExt;

namespace Deskizr.Application.Tickets.Handlers.UpdateSearchIndex;

/// <summary>The search index brought up to the tickets saved, or rebuilt (roadmap item P-016).</summary>
public interface IUpdateSearchIndexHandler
{
    /// <summary>The index updated with the tickets of the numbers, or rebuilt from every ticket without numbers.</summary>
    Task<Either<Error, Unit>> Handle(Contracts.Tickets.UpdateSearchIndex command, CancellationToken cancellationToken);
}

/// <summary>
/// The original's <c>TicketsChanged</c> handler (<c>App_Start/Startup.Search.cs:33-58</c>), which adds the tickets saved to the index in
/// place of their entries (<c>LuceneIndexProvider.AddItemsToIndexAsync</c>), and the index rebuilt from the database at start (DEV-12),
/// where the original only optimizes the index it kept.
/// </summary>
public sealed class UpdateSearchIndexHandler(ISearchIndexRepository tickets, ISearchIndexGateway index) : IUpdateSearchIndexHandler
{
    public async Task<Either<Error, Unit>> Handle(Contracts.Tickets.UpdateSearchIndex command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var items = await tickets.ItemsAsync(command.TicketIds, cancellationToken);
        if (command.TicketIds is null)
        {
            index.Rebuild(items);
        }
        else
        {
            index.Update(items);
        }

        return Unit.Default;
    }
}
