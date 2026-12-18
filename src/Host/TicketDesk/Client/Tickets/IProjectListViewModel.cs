using Deskizr.Contracts.Tickets;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>
/// The project list (the original's <c>ProjectSettingsController.Index</c> and <c>Views/ProjectSettings/Index.cshtml</c>): each project
/// with its tickets, a row that opens the project's edit page on a click, and the legend's more information shown and hidden. A list the
/// API cannot give shows the error page, as the original's failing action does.
/// </summary>
public interface IProjectListViewModel
{
    IReadOnlyList<ProjectListItemDto> Projects { get; }

    bool ShowMoreInfo { get; }

    Task LoadAsync();

    void ToggleMoreInfo();

    /// <summary>The project's edit page, as the row's link (the original's <c>clickable</c> row script).</summary>
    void Open(int projectId);
}
