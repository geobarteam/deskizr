namespace Deskizr.Application.Tickets.Domain;

/// <summary>A ticket added (roadmap item P-011), or one changed by an activity (P-012).</summary>
public interface ITicketRepository
{
    void Add(Ticket ticket);

    /// <summary>The ticket with its subscribers, its tags and its project, to change; null when it does not exist.</summary>
    Task<Ticket?> FindAsync(int ticketId, CancellationToken cancellationToken);

    /// <summary>The name of the project, null for one that does not exist (P-013).</summary>
    Task<string?> ProjectNameAsync(int projectId, CancellationToken cancellationToken);

    /// <summary>The application settings, the defaults while none are written (P-013).</summary>
    Task<ApplicationSetting> SettingsAsync(CancellationToken cancellationToken);
}
