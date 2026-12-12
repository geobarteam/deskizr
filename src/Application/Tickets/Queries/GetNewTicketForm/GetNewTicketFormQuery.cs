using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Application.Users.Queries.GetUsersInRole;
using Deskizr.Contracts.Tickets;
using Deskizr.Contracts.Users;
using LanguageExt;
using Microsoft.EntityFrameworkCore;

namespace Deskizr.Application.Tickets.Queries.GetNewTicketForm;

/// <summary>The new ticket form of the signed-in ticket user (roadmap item P-011).</summary>
public interface IGetNewTicketFormQuery
{
    Task<Either<Error, NewTicketFormDto>> Execute(Contracts.Tickets.GetNewTicketForm query, CancellationToken cancellationToken);
}

/// <summary>
/// The original's <c>TicketController.New</c> and <c>SetProjectInfoForModelAsync</c> (<c>TicketController.cs:61-76, 171-182</c>) with what
/// <c>Views/Ticket/New.cshtml</c> asks of <c>TicketExtensions</c> (<c>TicketExtensions.cs:89-176</c>): the editor of the settings; the
/// projects, and the project chosen first (the only one, or the user's selected project when there are more); the settings' lists; the
/// priority, the tags, the owner and the assigned user for the help desk (administrators included) and, as the permissions allow, for the
/// internal users; the owners are every ticket user, the assignable users the help desk, each once, by their display names.
/// </summary>
public sealed class GetNewTicketFormQuery(IReadOnlyDataStore store, IGetUsersInRoleQuery usersInRole) : IGetNewTicketFormQuery
{
    public async Task<Either<Error, NewTicketFormDto>> Execute(Contracts.Tickets.GetNewTicketForm query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var settings = await store.Query<ApplicationSetting>().SingleOrDefaultAsync(setting => setting.ApplicationName == ApplicationSetting.TicketDesk, cancellationToken)
            ?? ApplicationSetting.Default();
        var projects = await store.Query<Project>().OrderBy(project => project.ProjectName).Select(project => new ProjectMenuItemDto(project.ProjectId, project.ProjectName)).ToArrayAsync(cancellationToken);
        var isMultiProject = projects.Length > 1;
        var projectId = isMultiProject
            ? await SelectedProjectAsync(query.UserId, projects, cancellationToken)
            : await store.Query<Project>().OrderBy(project => project.ProjectId).Select(project => project.ProjectId).FirstOrDefaultAsync(cancellationToken);
        var permissions = settings.Permissions();
        var lists = settings.SelectLists();

        return new NewTicketFormDto(
            settings.DefaultTextEditorType() == "summernote",
            isMultiProject,
            projectId,
            projects,
            lists.TicketTypesList,
            lists.CategoryList,
            query.IsHelpDeskUser || permissions.AllowInternalUsersToEditPriority ? lists.PriorityList : null,
            query.IsHelpDeskUser || permissions.AllowInternalUsersToEditTags,
            query.IsHelpDeskUser || permissions.AllowInternalUsersToSetOwner
                ? await UsersAsync([TicketDeskRoles.InternalUsers, TicketDeskRoles.HelpDeskUsers, TicketDeskRoles.Administrators], cancellationToken)
                : null,
            query.UserId,
            query.IsHelpDeskUser || permissions.AllowInternalUsersToSetAssigned
                ? await UsersAsync([TicketDeskRoles.HelpDeskUsers, TicketDeskRoles.Administrators], cancellationToken)
                : null,
            query.DemoMode);
    }

    /// <summary>The user's selected project (<c>UserSettingsManager.GetUserSelectedProjectIdAsync</c>), 0 for none or one that no longer exists.</summary>
    private async Task<int> SelectedProjectAsync(string userId, ProjectMenuItemDto[] projects, CancellationToken cancellationToken)
    {
        var selected = await store.Query<UserSetting>().Where(setting => setting.UserId == userId).Select(setting => setting.SelectedProjectId).SingleOrDefaultAsync(cancellationToken) ?? 0;
        return projects.Any(project => project.ProjectId == selected) ? selected : 0;
    }

    /// <summary>The original's <c>TicketDeskRoleManager.GetUsersInRole</c>: the members of the roles, each once, by their display names.</summary>
    private async Task<UserOptionDto[]> UsersAsync(string[] roleNames, CancellationToken cancellationToken)
    {
        var users = new List<UserOptionDto>();
        foreach (var roleName in roleNames)
        {
            var members = (await usersInRole.Execute(new GetUsersInRole(roleName), cancellationToken)).IfLeft([]);
            users.AddRange(members.Where(member => users.TrueForAll(found => found.Id != member.Id)));
        }

        return [.. users.OrderBy(user => user.DisplayName, StringComparer.CurrentCulture)];
    }
}
