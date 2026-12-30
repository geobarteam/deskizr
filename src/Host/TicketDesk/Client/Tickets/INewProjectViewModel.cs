using Deskizr.Contracts.Tickets;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>
/// The new project page (the original's <c>ProjectSettingsController.New</c> and <c>Views/ProjectSettings/New.cshtml</c>): the form, the
/// API's refusal in the validation summary, the list after the project was created.
/// </summary>
public interface INewProjectViewModel
{
    ProjectForm Model { get; }

    IReadOnlyList<string> Errors { get; }

    /// <summary>A post the form's own rules refused: the API's earlier messages go.</summary>
    void Refused();

    Task SubmitAsync();
}
