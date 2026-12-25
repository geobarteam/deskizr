using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Contracts.Tickets;
using LanguageExt;

namespace Deskizr.Application.Tickets.Queries.GetDatabaseState;

/// <summary>
/// The original's <c>SystemInfoViewModel</c>, read for each request as the original builds it per request, with the setup's switch; the
/// Azure SQL service is the database's name when the edition names Azure (<c>SystemInfoViewModel.cs</c>, <c>AzureInfoViewModel</c>).
/// </summary>
public sealed class GetDatabaseStateQuery(IDatabaseSetupGateway database, SetupSetting setting) : IGetDatabaseStateQuery
{
    public async Task<Either<Error, DatabaseStateDto>> Execute(Contracts.Tickets.GetDatabaseState query, CancellationToken cancellationToken)
    {
        var state = await database.ReadStateAsync(cancellationToken);
        // Anonymous callers learn nothing of the server once there is nothing to set up (security review of 2026-12-20, F-4; DEV-48 for
        // the ready database): the two flags only, and the database exists when it is ready.
        if (!setting.Enabled || state.IsReady)
        {
            return new DatabaseStateDto(setting.Enabled, state.IsReady, state.IsReady, null, false, null, null, false, null, null, null);
        }

        return new DatabaseStateDto(
            setting.Enabled,
            state.DatabaseExists,
            state.IsReady,
            state.DbEdition,
            state.IsLocalDb,
            state.ServerName,
            state.SqlInstance,
            state.IsFileDatabase,
            state.DatabaseName,
            database.AzureWebSiteName,
            state.IsSqlAzure ? state.DatabaseName : null);
    }
}
