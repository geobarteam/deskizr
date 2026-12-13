using System.Globalization;
using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Application.Users.Queries.GetUserDisplayInfo;
using Deskizr.Contracts.Tickets;
using LanguageExt;
using Microsoft.EntityFrameworkCore;
using ControllerStrings = Deskizr.Contracts.Localization.Controllers.Strings;
using DomainStrings = Deskizr.Contracts.Localization.Domain.Strings;

namespace Deskizr.Application.Tickets.Queries.SearchTickets;

/// <summary>The signed-in user's search (roadmap item P-016).</summary>
public interface ISearchTicketsQuery
{
    /// <summary>The tickets found for the term in the user's selected project, best match first; none without a term.</summary>
    Task<Either<Error, SearchResultsDto>> Execute(Contracts.Tickets.SearchTickets query, CancellationToken cancellationToken);
}

/// <summary>
/// The original's <c>SearchController.Index</c> (<c>TicketDesk.Web.Client/Controllers/SearchController.cs:35-55</c>) with
/// <c>SearchManagerExtensions.SearchAsync</c>: the user's selected project, the index searched for the term in it, the tickets found read
/// in the order of their match; the project line when more than one project exists; each ticket as <c>Views/Search/Index.cshtml</c> shows it.
/// </summary>
public sealed class SearchTicketsQuery(
    IReadOnlyDataStore store,
    ISearchIndexGateway index,
    IGetUserDisplayInfoQuery userDisplayInfo,
    ITicketTextGateway text) : ISearchTicketsQuery
{
    public async Task<Either<Error, SearchResultsDto>> Execute(Contracts.Tickets.SearchTickets query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (string.IsNullOrEmpty(query.Term))
        {
            return new SearchResultsDto(null, []);
        }

        var setting = await store.Query<UserSetting>().SingleOrDefaultAsync(found => found.UserId == query.UserId, cancellationToken);
        var project = setting?.SelectedProjectId is { } selected and not 0
            ? await store.Query<Project>().SingleOrDefaultAsync(found => found.ProjectId == selected, cancellationToken)
            : null;
        var ids = index.Search(query.Term, project?.ProjectId ?? 0);
        var found = await store.Query<Ticket>()
            .Include(ticket => ticket.Project)
            .Where(ticket => ids.Contains(ticket.TicketId))
            .ToListAsync(cancellationToken);
        var rank = ids.Select((id, position) => (id, position)).ToDictionary(entry => entry.id, entry => entry.position);

        var names = (await userDisplayInfo.Execute(new Contracts.Users.GetUserDisplayInfo(), cancellationToken)).IfLeft([])
            .ToDictionary(user => user.Id, user => user.DisplayName);
        string? Name(string? userId) => userId is null ? null : names.GetValueOrDefault(userId);
        var multiProject = await store.Query<Project>().CountAsync(cancellationToken) > 1;

        // The resource of the request's culture, so no format is cached.
        var fromProject = ControllerStrings.ShowingFromProject;
        return new SearchResultsDto(
            !multiProject ? null
            : project is null ? ControllerStrings.ShowingFromAllProjects
            : string.Format(CultureInfo.CurrentCulture, fromProject, project.ProjectName),
            [.. found.OrderBy(ticket => rank[ticket.TicketId]).Select(ticket => new SearchResultDto(
                ticket.TicketId,
                ticket.Title,
                DomainStrings.ResourceManager.GetString("TicketStatus" + ticket.TicketStatus, DomainStrings.Culture) ?? ticket.TicketStatus.ToString(),
                ticket.Project?.ProjectName,
                string.IsNullOrEmpty(ticket.TagList) ? [] : ticket.TagList.Split(','),
                ticket.Priority,
                ticket.Category,
                ticket.TicketType,
                string.IsNullOrEmpty(ticket.AssignedTo) ? null : Name(ticket.AssignedTo),
                Name(ticket.Owner),
                Name(ticket.LastUpdateBy),
                ticket.LastUpdateDate,
                TicketSearch.DetailsText(text.ToSafeHtml(ticket.Details, ticket.IsHtml))))]);
    }
}
