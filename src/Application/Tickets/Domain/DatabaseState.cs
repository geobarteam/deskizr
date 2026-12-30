namespace Deskizr.Application.Tickets.Domain;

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
