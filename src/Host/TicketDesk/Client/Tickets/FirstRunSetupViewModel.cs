using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client.Shared.Services;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>The first-run setup's calls to the API (roadmap item P-024), answering a result in place of an exception.</summary>
public interface IFirstRunSetupServiceDelegate
{
    Task<ServiceResult<DatabaseStateDto>> GetStateAsync(CancellationToken cancellationToken);

    Task<ServiceResult<bool>> CreateDatabaseAsync(CreateDatabase form, CancellationToken cancellationToken);
}

public sealed class FirstRunSetupServiceDelegate : IFirstRunSetupServiceDelegate
{
    public Task<ServiceResult<DatabaseStateDto>> GetStateAsync(CancellationToken cancellationToken) => Task.FromResult(ServiceResult.Failed<DatabaseStateDto>("missing"));

    public Task<ServiceResult<bool>> CreateDatabaseAsync(CreateDatabase form, CancellationToken cancellationToken) => Task.FromResult(ServiceResult.Failed<bool>("missing"));
}
