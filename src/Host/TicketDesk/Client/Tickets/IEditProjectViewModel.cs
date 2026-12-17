using Deskizr.Contracts.Tickets;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>
/// A project's edit page (the original's <c>ProjectSettingsController.Edit</c> and <c>Delete</c>, <c>Views/ProjectSettings/Edit.cshtml</c>):
/// the list for a project that does not exist; a save that changed something goes to the list, one that changed nothing stays; the delete
/// dialog, offered while another project exists, asks for the project the tickets move to, and goes to the list after the delete or shows
/// the page again, read anew, when the original refuses it. A delete the API cannot do shows the error page.
/// </summary>
public interface IEditProjectViewModel
{
    ProjectForm Model { get; }

    ReassignProject Choice { get; }

    IReadOnlyList<string> Errors { get; }

    bool EnableDelete { get; }

    IReadOnlyList<ProjectMenuItemDto> ReassignList { get; }

    bool DeleteDialogOpen { get; }

    Task LoadAsync(int projectId);

    void Refused();

    Task SubmitAsync();

    void OpenDeleteDialog();

    void CloseDeleteDialog();

    Task DeleteAsync();
}
