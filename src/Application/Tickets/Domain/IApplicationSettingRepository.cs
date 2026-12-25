namespace Deskizr.Application.Tickets.Domain;

/// <summary>What the application settings page needs from the data store (roadmap item P-019).</summary>
public interface IApplicationSettingRepository
{
    /// <summary>TicketDesk's settings, tracked, or null when none are stored.</summary>
    Task<ApplicationSetting?> FindAsync(CancellationToken cancellationToken);

    void Add(ApplicationSetting settings);
}
