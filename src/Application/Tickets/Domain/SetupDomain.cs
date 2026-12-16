namespace Deskizr.Application.Tickets.Domain;

/// <summary>
/// The first-run setup's settings (roadmap item P-024), the API's: <c>TicketDesk:SetupEnabled</c> (the original's
/// <c>ticketdesk:SetupEnabled</c>, on in its committed Web.config), and the demo settings the seed after create-database reads, as the
/// original's migrations' seed reads them.
/// </summary>
public sealed record SetupSetting(bool Enabled, bool DemoMode, bool ResetDemoData);

/// <summary>
/// The database as the setup sees it (the original's <c>SystemInfoViewModel.DatabaseInfoViewModel</c> and <c>DatabaseStatusViewModel</c>):
/// its server's edition and <c>IsLocalDB</c> answer, its connection string's server, instance and database (or file), whether it exists,
/// and how many tables it holds.
/// </summary>
public sealed record DatabaseState(
    string? DbEdition,
    bool IsLocalDb,
    string? ServerName,
    string? SqlInstance,
    bool IsFileDatabase,
    string? DatabaseName,
    bool DatabaseExists,
    int TableCount)
{
    /// <summary>The original's <c>DatabaseConfig.IsDatabaseReady</c>: the database exists and is not empty (its legacy check is P-024's Drop's).</summary>
    public bool IsReady => DatabaseExists && TableCount > 0;

    /// <summary>The original's <c>AzureInfoViewModel.IsSqlAzure</c>: the edition names Azure.</summary>
    public bool IsSqlAzure => DbEdition is not null && DbEdition.Contains("azure", StringComparison.OrdinalIgnoreCase);
}

/// <summary>The gateway to the database server for the setup: the database's state, and the database and its schema made.</summary>
public interface IDatabaseSetupGateway
{
    Task<DatabaseState> ReadStateAsync(CancellationToken cancellationToken);

    /// <summary>Creates the database when it does not exist, then runs every migration script on it (EF Core creates nothing).</summary>
    Task CreateAsync(CancellationToken cancellationToken);

    /// <summary>The App Service's site name (<c>WEBSITE_SITE_NAME</c>), or none.</summary>
    string? AzureWebSiteName { get; }
}
