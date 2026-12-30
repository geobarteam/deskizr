namespace Deskizr.Contracts.Tickets;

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
