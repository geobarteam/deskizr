using Deskizr.Application.Shared.Domain;
using LanguageExt;

namespace Deskizr.Application.Tickets.Handlers.UpdateSearchIndex;

/// <summary>The search index brought up to the tickets saved, or rebuilt (roadmap item P-016).</summary>
public interface IUpdateSearchIndexHandler
{
    /// <summary>The index updated with the tickets of the numbers, or rebuilt from every ticket without numbers.</summary>
    Task<Either<Error, Unit>> Handle(Contracts.Tickets.UpdateSearchIndex command, CancellationToken cancellationToken);
}
