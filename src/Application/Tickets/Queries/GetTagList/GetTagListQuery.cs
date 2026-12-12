using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Contracts.Tickets;
using LanguageExt;
using Microsoft.EntityFrameworkCore;

namespace Deskizr.Application.Tickets.Queries.GetTagList;

/// <summary>The tag picker's suggestions (roadmap item P-007).</summary>
public interface IGetTagListQuery
{
    Task<Either<Error, TagSuggestionDto[]>> Execute(Contracts.Tickets.GetTagList query, CancellationToken cancellationToken);
}

/// <summary>
/// The original's <c>AutoCompleteController.TagList</c> (<c>TicketDesk.Web.Client/Controllers/AutoCompleteController.cs:31-48</c>): the
/// distinct tag names that start with the term (by the database's collation, a wildcard taken as itself), in the database's order, at
/// most 10; an empty term matches every name, no term none.
/// </summary>
public sealed class GetTagListQuery(IReadOnlyDataStore store) : IGetTagListQuery
{
    private const int Limit = 10;

    public async Task<Either<Error, TagSuggestionDto[]>> Execute(Contracts.Tickets.GetTagList query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (query.Term is not { } term)
        {
            return System.Array.Empty<TagSuggestionDto>();
        }

        var names = await store.Query<TicketTag>()
            .Where(tag => tag.TagName.StartsWith(term))
            .Select(tag => tag.TagName)
            .Distinct()
            .OrderBy(name => name)
            .Take(Limit)
            .ToArrayAsync(cancellationToken);
        return names.Select(name => new TagSuggestionDto(name, name)).ToArray();
    }
}
