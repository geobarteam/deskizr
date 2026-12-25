using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Contracts.Tickets;
using LanguageExt;

namespace Deskizr.Application.Tickets.Handlers.DeleteProject;

/// <summary>
/// The original's <c>ProjectSettingsController.Delete</c>: a project that does not exist sends back to the list; with one project only, or
/// no project to move the tickets to, nothing changes and the edit page shows again; otherwise the tickets move and the project goes, and
/// the original's redirect to the deleted project's edit page sends to the list. As the original's save does (<c>TdDomainContext.OnSaving</c>,
/// roadmap Q-12), each ticket moved is last updated by the administrator at that moment, its owner and assignee subscribed; the users who had
/// the project selected have all projects selected; and the tickets moved are queued for the search index after the save (DEV-13).
/// </summary>
public sealed class DeleteProjectHandler(
    IProjectRepository projects,
    IUserSettingRepository settings,
    IUnitOfWork unitOfWork,
    IClock clock,
    ISearchIndexQueueGateway searchIndex) : IDeleteProjectHandler
{
    public async Task<Either<Error, ProjectDeletedDto>> Handle(Contracts.Tickets.DeleteProject command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var project = await projects.FindAsync(command.ProjectId, cancellationToken);
        if (project is null)
        {
            return new ProjectDeletedDto(true);
        }

        var count = await projects.CountAsync(cancellationToken);
        var reassignTo = await projects.FindAsync(command.ReassignTo, cancellationToken);
        if (!ProjectSettings.MayDelete(count, reassignTo))
        {
            return new ProjectDeletedDto(false);
        }

        var tickets = await projects.TicketsOfAsync(command.ProjectId, cancellationToken);
        var now = clock.Now.ToLocalTime();
        foreach (var ticket in tickets)
        {
            TicketWorkflow.MoveToProject(ticket, command.ReassignTo, command.UserId, now);
        }

        foreach (var setting in await settings.WithProjectSelectedAsync(command.ProjectId, cancellationToken))
        {
            setting.SelectedProjectId = 0;
        }

        projects.Remove(project);
        await unitOfWork.SaveAsync(cancellationToken);
        searchIndex.Enqueue([.. tickets.Select(ticket => ticket.TicketId)]);
        return new ProjectDeletedDto(true);
    }
}
