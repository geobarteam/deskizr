using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client.Shared.Services;
using Refit;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

public sealed class FirstRunSetupServiceDelegate(IFirstRunSetupApi api) : IFirstRunSetupServiceDelegate
{
    /// <summary>The state; an API that cannot be reached is a failure like any other (Refit's generated client wraps it in its <c>ApiRequestException</c>).</summary>
    public async Task<ServiceResult<DatabaseStateDto>> GetStateAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await ServiceCalls.CallAsync(() => api.GetStateAsync(cancellationToken));
        }
        catch (ApiRequestException)
        {
            return ServiceResult.Failed<DatabaseStateDto>(ServiceCalls.Unreachable);
        }
    }

    public Task<IReadOnlyList<KeyValuePair<string, string>>> CreateDatabaseAsync(CreateDatabase form, CancellationToken cancellationToken) =>
        ServiceCalls.FieldRefusalAsync(() => api.CreateDatabaseAsync(form, cancellationToken));
}
