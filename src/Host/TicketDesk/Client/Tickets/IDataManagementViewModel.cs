namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>
/// The demo data page (roadmap item P-025; the original's <c>DataManagementController</c> and <c>Views/DataManagement/Demo.cshtml</c>): each
/// action asked of the API, then its outcome alone, as the original renders the page again for each action. A failure of the API shows the
/// error page, as the original's failing action does.
/// </summary>
public interface IDataManagementViewModel
{
    /// <summary>The API runs in demo mode: only then is "Create Demo Data" offered (DEV-45).</summary>
    bool DemoMode { get; }

    /// <summary>The message shown when the API refused "Create Demo Data" out of demo mode (403, DEV-45), or null.</summary>
    string? Refusal { get; }

    /// <summary>Asks the API whether it runs in demo mode.</summary>
    Task LoadAsync(CancellationToken cancellationToken);

    /// <summary>All data was removed by the last action: "Removed".</summary>
    bool DemoDataRemoved { get; }

    /// <summary>The demo data was created by the last action: "Created".</summary>
    bool DemoDataCreated { get; }

    Task RemoveDemoDataAsync();

    Task CreateDemoDataAsync();
}
