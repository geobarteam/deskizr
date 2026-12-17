using Refit;

namespace Deskizr.Contracts.Tickets;

/// <summary>The database's state for the first-run setup (roadmap item P-024).</summary>
public sealed record GetDatabaseState;

/// <summary>
/// The database's state (the original's <c>SystemInfoViewModel</c>): whether the setup is on (<c>ticketdesk:SetupEnabled</c>), whether the
/// database exists and is ready (it has tables), the server's edition and its <c>IsLocalDB</c> answer, the server and instance names, the
/// database's name or file, and the Azure site and Azure SQL service when there are any.
/// </summary>
public sealed record DatabaseStateDto(
    bool SetupEnabled,
    bool DatabaseExists,
    bool IsDatabaseReady,
    string? DbEdition,
    bool IsLocalDb,
    string? ServerName,
    string? SqlInstance,
    bool IsFileDatabase,
    string? DatabaseName,
    string? AzureWebSiteName,
    string? AzureSqlService)
{
    /// <summary>Every page goes to the setup page (the original's <c>DbSetupFilter</c>, added while the setup is on and the database not ready).</summary>
    public bool NeedsSetup => SetupEnabled && !IsDatabaseReady;
}

/// <summary>The create-database form of the first-run setup (<c>Views/FirstRunSetup/_NewDatabase.cshtml</c>): the first administrator.</summary>
public sealed record CreateDatabase
{
    public string Email { get; init; } = string.Empty;

    public string Password { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;
}

/// <summary>What create-database made: whether the API runs in demo mode, so that the seed that follows the schema seeds the demo data too.</summary>
public sealed record CreatedDatabaseDto(bool DemoMode, bool ResetDemoData);

/// <summary>
/// The first-run setup's API (roadmap item P-024; the original's <c>FirstRunSetupController</c>), anonymous as the original's; create-database
/// a JSON request (DEV-7), refused once the database is ready (DEV-20). The routes equal the controller's.
/// </summary>
public interface IFirstRunSetupApi
{
    /// <summary>The database's state.</summary>
    [Get("/api/first-run-setup")]
    Task<DatabaseStateDto> GetStateAsync(CancellationToken cancellationToken);

    /// <summary>The database, its schema and its first administrator; 204, 404 with the setup off, 409 on a ready database. As on the original, only the form's fields require their values.</summary>
    [Post("/api/first-run-setup/create-database")]
    Task CreateDatabaseAsync([Body] CreateDatabase form, CancellationToken cancellationToken);
}
