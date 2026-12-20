using Deskizr.Application.Tickets.Domain;
using Deskizr.Application.Tickets.Queries.GetDatabaseState;
using Deskizr.Contracts.Tickets;
using NSubstitute;
using Shouldly;

namespace Deskizr.Test.Unit.Tickets;

/// <summary>
/// P-024: the database state the setup reads (the original's <c>DatabaseConfig.IsDatabaseReady</c> and <c>AzureInfoViewModel.IsSqlAzure</c>):
/// an existing database without tables is not ready, and an Azure SQL edition names the database as the Azure SQL service.
/// </summary>
public sealed class GetDatabaseStateQueryTests
{
    private readonly IDatabaseSetupGateway _database = Substitute.For<IDatabaseSetupGateway>();

    [Fact]
    [Trait("Item", "P-024")]
    public async Task An_existing_database_without_tables_is_not_ready()
    {
        _database.ReadStateAsync(Arg.Any<CancellationToken>()).Returns(new DatabaseState("Express Edition", true, "localhost", null, false, "Deskizr", true, 0));

        var state = await Execute();

        (state.DatabaseExists, state.IsDatabaseReady, state.AzureSqlService).ShouldBe((true, false, (string?)null));
    }

    [Fact]
    [Trait("Item", "P-024")]
    public async Task An_azure_sql_edition_names_the_database_as_the_azure_sql_service()
    {
        _database.ReadStateAsync(Arg.Any<CancellationToken>()).Returns(new DatabaseState("SQL Azure", false, "deskizr.database.windows.net", null, false, "Deskizr", true, 0));

        var state = await Execute();

        // A database not ready yet: once it is, the state names nothing of the server (DEV-48).
        (state.IsDatabaseReady, state.AzureSqlService).ShouldBe((false, "Deskizr"));
    }

    private async Task<DatabaseStateDto> Execute()
    {
        var result = await new GetDatabaseStateQuery(_database, new SetupSetting(true, false, false)).Execute(new GetDatabaseState(), CancellationToken.None);
        return result.Match(Right: state => state, Left: error => throw new InvalidOperationException(error.ToString()));
    }
}
