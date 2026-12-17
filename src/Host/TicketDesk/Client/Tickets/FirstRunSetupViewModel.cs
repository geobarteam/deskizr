using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client.Shared.Services;
using Deskizr.Host.TicketDesk.Client.Users;
using Refit;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>The first-run setup's calls to the API (roadmap item P-024), answering a result in place of an exception.</summary>
public interface IFirstRunSetupServiceDelegate
{
    Task<ServiceResult<DatabaseStateDto>> GetStateAsync(CancellationToken cancellationToken);

    /// <summary>No refusal on success; otherwise each message of the API with its field (a password the rules refuse, DEV-41), or its title.</summary>
    Task<IReadOnlyList<KeyValuePair<string, string>>> CreateDatabaseAsync(CreateDatabase form, CancellationToken cancellationToken);
}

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

public sealed class SetupGateViewModel(IFirstRunSetupServiceDelegate setup) : ISetupGateViewModel
{
    private bool _ready;

    public async Task<bool> NeedsSetupAsync(CancellationToken cancellationToken)
    {
        if (_ready)
        {
            return false;
        }

        var state = await setup.GetStateAsync(cancellationToken);
        _ready = state.Value is { NeedsSetup: false };
        return state.Value is { NeedsSetup: true };
    }
}

/// <summary>
/// The setup page (<c>Views/FirstRunSetup/Index.cshtml</c> and its partials, the original's <c>FirstRunSetupController</c>): the database's
/// state, the Create Database form while the database is neither ready nor (the Drop's) legacy, and Setup Complete once it is ready; with
/// the setup off, home (<c>WhenSetupEnabledAttribute</c>). The original signs the visitor out each time it shows the page
/// (<c>SetupCompleteInfo</c>). A password the rules refuse is named above the form (DEV-41); any other failed create-database shows the error page, as the original's failing action does.
/// </summary>
public interface IFirstRunSetupViewModel
{
    DatabaseStateDto? State { get; }

    string Email { get; set; }

    string Password { get; set; }

    string DisplayName { get; set; }

    /// <summary>The password rule's refusal of the last create-database, shown above the form (DEV-41); empty otherwise.</summary>
    IReadOnlyList<string> Refusals { get; }

    /// <summary>The server type as the original shows it: "LocalDb - " before the edition when the server answered its <c>IsLocalDB</c>.</summary>
    string ServerType { get; }

    /// <summary>The state read, and the visitor signed out; false when the setup is off and the page gives way to home.</summary>
    Task<bool> LoadAsync();

    Task CreateDatabaseAsync();
}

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
