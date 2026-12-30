using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client.Shared.Services;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>The first-run setup's calls to the API (roadmap item P-024), answering a result in place of an exception.</summary>
public interface IFirstRunSetupServiceDelegate
{
    Task<ServiceResult<DatabaseStateDto>> GetStateAsync(CancellationToken cancellationToken);

    /// <summary>No refusal on success; otherwise each message of the API with its field (a password the rules refuse, DEV-41), or its title.</summary>
    Task<IReadOnlyList<KeyValuePair<string, string>>> CreateDatabaseAsync(CreateDatabase form, CancellationToken cancellationToken);
}
