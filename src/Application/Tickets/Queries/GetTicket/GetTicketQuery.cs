using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Application.Users.Queries.GetUserDisplayInfo;
using Deskizr.Contracts.Tickets;
using LanguageExt;
using Microsoft.EntityFrameworkCore;
using DomainStrings = Deskizr.Contracts.Localization.Domain.Strings;

namespace Deskizr.Application.Tickets.Queries.GetTicket;

/// <summary>One ticket's page for the signed-in ticket user (roadmap item P-010).</summary>
public interface IGetTicketQuery
{
    /// <summary>The ticket; not found for a ticket that does not exist.</summary>
    Task<Either<Error, TicketDto>> Execute(Contracts.Tickets.GetTicket query, CancellationToken cancellationToken);
}

/// <summary>
/// The original's <c>TicketController.Index</c>, <c>TicketDetails</c>, <c>TicketEvents</c> and <c>TicketFiles</c>
/// (<c>TicketDesk.Web.Client/Controllers/TicketController.cs:47-59, 118-143</c>) with <c>TicketActivityController.ActivityButtons</c>: the
/// ticket with its project (shown when any project exists), its tags, its users by their display names, its details and comments as
/// sanitized HTML, its events newest first, its subscribers, the activities the user may use and its files. The ticket is read by any
/// ticket user, whoever owns it, as in the original.
/// </summary>
public sealed class GetTicketQuery(
    IReadOnlyDataStore store,
    IGetUserDisplayInfoQuery userDisplayInfo,
    ITicketTextGateway text,
    IAttachmentStoreGateway attachments) : IGetTicketQuery
{
    public async Task<Either<Error, TicketDto>> Execute(Contracts.Tickets.GetTicket query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var ticket = await store.Query<Ticket>()
            .Include(found => found.Project)
            .Include(found => found.TicketEvents)
            .Include(found => found.TicketSubscribers)
            .AsSplitQuery()
            .SingleOrDefaultAsync(found => found.TicketId == query.TicketId, cancellationToken);
        if (ticket is null)
        {
            return Error.NotFound($"No ticket {query.TicketId}.");
        }

        var names = (await userDisplayInfo.Execute(new Contracts.Users.GetUserDisplayInfo(), cancellationToken)).IfLeft([])
            .ToDictionary(user => user.Id, user => user.DisplayName);
        string? Name(string? userId) => userId is null ? null : names.GetValueOrDefault(userId);
        var displayProjects = await store.Query<Project>().AnyAsync(cancellationToken);

        return new TicketDto(
            ticket.TicketId,
            ticket.Title,
            ticket.TicketStatus.ToString(),
            DomainStrings.ResourceManager.GetString("TicketStatus" + ticket.TicketStatus, DomainStrings.Culture) ?? ticket.TicketStatus.ToString(),
            displayProjects ? ticket.Project?.ProjectName : null,
            string.IsNullOrEmpty(ticket.TagList) ? [] : ticket.TagList.Split(','),
            ticket.Priority,
            ticket.Category,
            ticket.TicketType,
            string.IsNullOrEmpty(ticket.AssignedTo) ? null : Name(ticket.AssignedTo),
            Name(ticket.Owner),
            Name(ticket.LastUpdateBy),
            ticket.LastUpdateDate,
            Name(ticket.CurrentStatusSetBy),
            ticket.CurrentStatusDate,
            Name(ticket.CreatedBy),
            ticket.CreatedDate,
            ticket.DueDate,
            ticket.TargetDate,
            ticket.ResolutionDate,
            ticket.EstimatedDuration,
            ticket.ActualDuration,
            text.ToSafeHtml(ticket.Details, ticket.IsHtml),
            [.. ticket.TicketSubscribers.Select(subscriber => Name(subscriber.SubscriberId) ?? string.Empty)],
            ticket.TicketSubscribers.Any(subscriber => subscriber.SubscriberId == query.UserId),
            [.. TicketActivities.ValidFor(ticket, query.UserId, query.IsAdministrator, query.IsHelpDeskUser, isInternalUser: true)
                .Select(activity => new TicketActivityDto(activity.ToString(), DisplayName(activity)))],
            [.. ticket.TicketEvents.OrderByDescending(ticketEvent => ticketEvent.EventDate).Select(ticketEvent => new TicketEventDto(
                Name(ticketEvent.EventBy),
                ticketEvent.EventDescription,
                ticketEvent.EventDate,
                Comment(ticketEvent)))],
            [.. attachments.ListAttachments(ticket.TicketId)]);
    }

    /// <summary>The label of an activity's button: its <c>Display</c> name (<c>TicketDesk.Domain/Model/TicketActivity.cs</c>).</summary>
    internal static string DisplayName(TicketActivity activity) => activity switch
    {
        TicketActivity.AddComment => DomainStrings.TicketActivity_Comment,
        TicketActivity.SupplyMoreInfo => DomainStrings.TicketActivity_ProvideInfo,
        TicketActivity.CancelMoreInfo => DomainStrings.TicketActivity_CancelMoreInfo,
        TicketActivity.RequestMoreInfo => DomainStrings.TicketActivity_RequestMoreInfo,
        TicketActivity.TakeOver => DomainStrings.TicketActivity_TakeOver,
        TicketActivity.Resolve => DomainStrings.TicketActivity_Resolve,
        TicketActivity.Assign => DomainStrings.TicketActivity_Assign,
        TicketActivity.ReAssign => DomainStrings.TicketActivity_ReAssign,
        TicketActivity.Pass => DomainStrings.TicketActivity_Pass,
        TicketActivity.Close => DomainStrings.TicketActivity_Close,
        TicketActivity.ReOpen => DomainStrings.TicketActivity_ReOpen,
        TicketActivity.GiveUp => DomainStrings.TicketActivity_GiveUp,
        TicketActivity.ForceClose => DomainStrings.TicketActivity_ForceClose,
        TicketActivity.ModifyAttachments => DomainStrings.TicketActivity_EditAttachments,
        TicketActivity.EditTicketInfo => DomainStrings.TicketActivity_Edit,
        TicketActivity.Create => DomainStrings.TicketActivity_Create,
        _ => DomainStrings.TicketActivity_CreateOnBehalfOf,
    };

    /// <summary>An event's comment as sanitized HTML, none when it renders to nothing (<c>_TicketEvents.cshtml:342-348</c>).</summary>
    private string? Comment(TicketEvent ticketEvent)
    {
        var html = text.ToSafeHtml(ticketEvent.Comment, ticketEvent.IsHtml);
        return string.IsNullOrEmpty(html) ? null : html;
    }
}
