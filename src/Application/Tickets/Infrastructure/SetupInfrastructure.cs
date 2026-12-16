using Deskizr.Application.Shared.Infrastructure;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Migrations;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Deskizr.Application.Tickets.Infrastructure;

/// <summary>
/// The database server as the first-run setup reads it (roadmap item P-024), on the data store's own connection string. The state as the
/// original's <c>SystemInfoViewModel</c> reads it: the edition and <c>IsLocalDB</c> asked of the server's master catalogue with a five
/// second timeout, each left empty when the server does not answer; the server and instance from the data source (its parts around
/// <c>\</c>); the database's name, or its file when one is attached; whether the database exists, and how many base tables it holds.
/// </summary>
public sealed class DatabaseSetupGateway(DataStore store) : IDatabaseSetupGateway
{
    public string? AzureWebSiteName => Environment.GetEnvironmentVariable("WEBSITE_SITE_NAME") is { Length: > 0 } name ? name : null;

    private SqlConnectionStringBuilder Connection => new(store.Database.GetConnectionString());

    public async Task<DatabaseState> ReadStateAsync(CancellationToken cancellationToken)
    {
        var connection = Connection;
        var source = connection.DataSource.Split('\\');
        var isFile = !string.IsNullOrEmpty(connection.AttachDBFilename);
        var name = isFile ? connection.AttachDBFilename : connection.InitialCatalog;
        var edition = await MasterScalarAsync("SELECT SERVERPROPERTY('Edition')", cancellationToken);
        // The original reads IsLocalDB `as int?`, which has a value whenever the server answers: 0 on any SQL Server is "LocalDb" there too.
        var isLocalDb = await MasterScalarAsync("SELECT SERVERPROPERTY('IsLocalDB')", cancellationToken) is int;
        var exists = await MasterScalarAsync($"SELECT DB_ID(N'{connection.InitialCatalog.Replace("'", "''", StringComparison.Ordinal)}')", cancellationToken) is not null;
        var tables = exists ? await TableCountAsync(cancellationToken) : 0;
        return new DatabaseState(edition as string, isLocalDb, source[0], source.Length > 1 ? source[1] : null, isFile, name, exists, tables);
    }

    public async Task CreateAsync(CancellationToken cancellationToken)
    {
        var connection = Connection;
        var database = connection.InitialCatalog.Replace("]", "]]", StringComparison.Ordinal);
        await using (var master = new SqlConnection(MasterConnectionString()))
        {
            await master.OpenAsync(cancellationToken);
            await using var command = master.CreateCommand();
            command.CommandText = $"IF DB_ID(N'{connection.InitialCatalog.Replace("'", "''", StringComparison.Ordinal)}') IS NULL CREATE DATABASE [{database}];";
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        // A connection that failed on the missing database may be kept in the pool's error state: the next ones are opened afresh.
        SqlConnection.ClearPool(new SqlConnection(connection.ConnectionString));
        var result = MigrationRunner.Run(connection.ConnectionString);
        if (!result.Successful)
        {
            throw new InvalidOperationException($"The migration scripts failed at {result.ErrorScript?.Name}.", result.Error);
        }
    }

    private string MasterConnectionString() =>
        new SqlConnectionStringBuilder(Connection.ConnectionString) { AttachDBFilename = string.Empty, InitialCatalog = "master", ConnectTimeout = 5 }.ConnectionString;

    private async Task<object?> MasterScalarAsync(string sql, CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = new SqlConnection(MasterConnectionString());
            await connection.OpenAsync(cancellationToken);
            await using var command = connection.CreateCommand();
            command.CommandTimeout = 5;
            command.CommandText = sql;
            var value = await command.ExecuteScalarAsync(cancellationToken);
            return value is DBNull ? null : value;
        }
        catch (SqlException)
        {
            // The original eats every failure of these reads and leaves the value empty.
            return null;
        }
    }

    private async Task<int> TableCountAsync(CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(Connection.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_TYPE = 'BASE TABLE'";
        return (int)(await command.ExecuteScalarAsync(cancellationToken))!;
    }
}
