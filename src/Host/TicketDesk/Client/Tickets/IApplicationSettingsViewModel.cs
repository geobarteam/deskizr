using Deskizr.Contracts.Tickets;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>
/// The application settings page (the original's <c>ApplicationSettingsController.Index</c> and <c>Views/ApplicationSettings/Index.cshtml</c>):
/// the stored settings, the lists started on them once the page shows them; the save sends the form with what the lists hold and shows
/// the page again with what was saved. Settings the API cannot give or save show the error page, as the original's failing action does.
/// </summary>
public interface IApplicationSettingsViewModel
{
    ApplicationSettingsForm Model { get; }

    Task LoadAsync();

    /// <summary>Starts the lists after a render that shows new values; nothing otherwise.</summary>
    Task ShowListsAsync();

    Task SubmitAsync();

    Task StopAsync();
}
