using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client.Shared.Services;
using Deskizr.Host.TicketDesk.Client.Users;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

public sealed class FirstRunSetupViewModel(IFirstRunSetupServiceDelegate setup, ICurrentUserService currentUser) : IFirstRunSetupViewModel
{
    public DatabaseStateDto? State { get; private set; }

    public string Email { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public IReadOnlyList<string> Refusals { get; private set; } = [];

    public string ServerType => (State?.IsLocalDb == true ? "LocalDb - " : string.Empty) + State?.DbEdition;

    public async Task<bool> LoadAsync()
    {
        State = Done(await setup.GetStateAsync(CancellationToken.None));
        if (!State.SetupEnabled)
        {
            return false;
        }

        await currentUser.EnsureLoadedAsync(CancellationToken.None);
        if (currentUser.User is not null)
        {
            await currentUser.SignOutAsync(CancellationToken.None);
        }

        return true;
    }

    public async Task CreateDatabaseAsync()
    {
        var refused = await setup.CreateDatabaseAsync(new CreateDatabase { Email = Email, Password = Password, DisplayName = DisplayName }, CancellationToken.None);
        if (refused.Count > 0 && refused.All(refusal => refusal.Key == nameof(CreateDatabase.Password)))
        {
            Refusals = [.. refused.Select(refusal => refusal.Value)];
            return;
        }

        if (refused.Count > 0)
        {
            throw new InvalidOperationException(refused[0].Value);
        }

        Refusals = [];
        State = Done(await setup.GetStateAsync(CancellationToken.None));
    }

    private static T Done<T>(ServiceResult<T> result) =>
        result.Error is null ? result.Value! : throw new InvalidOperationException(result.Error);
}
