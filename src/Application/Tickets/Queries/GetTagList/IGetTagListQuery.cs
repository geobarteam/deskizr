using Deskizr.Application.Shared.Domain;
using Deskizr.Contracts.Tickets;
using LanguageExt;

namespace Deskizr.Application.Tickets.Queries.GetTagList;

/// <summary>The tag picker's suggestions (roadmap item P-007).</summary>
public interface IGetTagListQuery
{
    Task<Either<Error, TagSuggestionDto[]>> Execute(Contracts.Tickets.GetTagList query, CancellationToken cancellationToken);
}
