namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>
/// The gate in front of every page (the original's <c>DbSetupFilter</c>, roadmap item P-024): while the setup is on and the database not
/// ready, a page goes to the setup page. Once the API says ready, it is not asked again: the original removes its filter for good after
/// create-database. A state the API cannot give lets the page show, as the original's filter is there only when its start saw an empty
/// database.
/// </summary>
public interface ISetupGateViewModel
{
    /// <summary>True when the page asked for must give way to the setup page.</summary>
    Task<bool> NeedsSetupAsync(CancellationToken cancellationToken);
}
