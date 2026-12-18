namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>
/// The demo data page (roadmap item P-025; the original's <c>DataManagementController</c> and <c>Views/DataManagement/Demo.cshtml</c>): each
/// action asked of the API, then its outcome alone, as the original renders the page again for each action. A failure of the API shows the
/// error page, as the original's failing action does.
/// </summary>
public interface IDataManagementViewModel
{
    /// <summary>All data was removed by the last action: "Removed".</summary>
    bool DemoDataRemoved { get; }

    /// <summary>The demo data was created by the last action: "Created".</summary>
    bool DemoDataCreated { get; }

    Task RemoveDemoDataAsync();

    Task CreateDemoDataAsync();
}
