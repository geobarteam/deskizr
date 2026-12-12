using Refit;

namespace Deskizr.Contracts.Tickets;

/// <summary>
/// The domain data a start of the API seeds (roadmap item P-003): on a new database the Default project and, in demo mode, the demo
/// data; with <paramref name="ResetDemoData"/> the demo data again on every start (the original's
/// <c>TicketDesk.Domain/Migrations/Configuration.cs:31-44</c> and <c>TicketDesk.Web.Client/App_Start/DatabaseConfig.cs:47-75, 121-129</c>).
/// </summary>
public sealed record SeedTicketData(bool DemoMode, bool ResetDemoData);

/// <summary>
/// The tag names that start with <paramref name="Term"/> (roadmap item P-007); no term, no names, as the original's
/// <c>StartsWith(null)</c> matches none.
/// </summary>
public sealed record GetTagList(string? Term);

/// <summary>One suggestion of the tag picker, in the shape select2 reads: the tag name as its id and as its text.</summary>
public sealed record TagSuggestionDto(string Id, string Text);

/// <summary>The tickets' API for the ticket users (internal, help desk, administrators): the route equals the controller's.</summary>
public interface ITicketsApi
{
    /// <summary>At most 10 distinct tag names that start with the term, for the tag picker (the original's <c>/auto-complete/tag-list</c>).</summary>
    [Get("/api/auto-complete/tag-list")]
    Task<TagSuggestionDto[]> GetTagListAsync([Query] string? term, CancellationToken cancellationToken);
}
