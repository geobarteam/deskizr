using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Application.Users.Queries.GetUsersInRole;
using Deskizr.Contracts.Tickets;
using Deskizr.Contracts.Users;
using LanguageExt;
using Microsoft.EntityFrameworkCore;

namespace Deskizr.Application.Tickets.Queries.GetTicketActivityForm;

/// <summary>The form of an activity on a ticket's page (roadmap item P-012).</summary>
public interface IGetTicketActivityFormQuery
{
    /// <summary>The form; not found for a ticket or an activity that does not exist.</summary>
    Task<Either<Error, TicketActivityFormDto>> Execute(Contracts.Tickets.GetTicketActivityForm query, CancellationToken cancellationToken);
}

/// <summary>
/// The original's <c>TicketActivityController.LoadActivity</c> (<c>TicketActivityController.cs:42-56</c>) with what
/// <c>Views/TicketActivity/_ActivityForm.cshtml</c> and <c>_ChangeAssignment.cshtml</c> ask of <c>TicketExtensions</c>
/// (<c>TicketExtensions.cs:89-147</c>): the activity's label, its comment required or not, the editor of the settings, and for a change of
/// assignment the help desk (administrators included) but the ticket's assignee, by their display names, and the settings' priorities with
/// the ticket's own. Like the original's, the form is given whether or not the user may use the activity; its post decides.
/// </summary>
public sealed class GetTicketActivityFormQuery(IReadOnlyDataStore store, IGetUsersInRoleQuery usersInRole) : IGetTicketActivityFormQuery
{
    public async Task<Either<Error, TicketActivityFormDto>> Execute(Contracts.Tickets.GetTicketActivityForm query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var ticket = await store.Query<Ticket>().SingleOrDefaultAsync(found => found.TicketId == query.TicketId, cancellationToken);
        if (ticket is null)
        {
            return Error.NotFound($"No ticket {query.TicketId}.");
        }

        if (!TicketActivityNames.TryParse(query.Activity, out var activity))
        {
            return Error.NotFound($"No activity {query.Activity}.");
        }

        var settings = await store.Query<ApplicationSetting>().SingleOrDefaultAsync(setting => setting.ApplicationName == ApplicationSetting.TicketDesk, cancellationToken)
            ?? ApplicationSetting.Default();
        var changesAssignment = activity is TicketActivity.Assign or TicketActivity.ReAssign or TicketActivity.Pass;
        return new TicketActivityFormDto(
            activity.ToString(),
            GetTicket.GetTicketQuery.DisplayName(activity),
            TicketWorkflow.IsCommentRequired(activity),
            settings.DefaultTextEditorType() == "summernote",
            changesAssignment ? [.. (await HelpDeskAsync(cancellationToken)).Where(user => user.Id != ticket.AssignedTo)] : null,
            changesAssignment ? settings.SelectLists().PriorityList : null,
            changesAssignment ? ticket.Priority : null);
    }

    /// <summary>The original's <c>GetTdHelpDeskUsers</c>: the members of the help desk and administrators roles, each once, by their display names.</summary>
    private async Task<UserOptionDto[]> HelpDeskAsync(CancellationToken cancellationToken)
    {
        var users = new List<UserOptionDto>();
        foreach (var roleName in new[] { TicketDeskRoles.HelpDeskUsers, TicketDeskRoles.Administrators })
        {
            var members = (await usersInRole.Execute(new GetUsersInRole(roleName), cancellationToken)).IfLeft([]);
            users.AddRange(members.Where(member => users.TrueForAll(found => found.Id != member.Id)));
        }

        return [.. users.OrderBy(user => user.DisplayName, StringComparer.CurrentCulture)];
    }
}
