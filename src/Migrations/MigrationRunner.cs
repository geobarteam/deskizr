using DbUp;
using DbUp.Engine;
using DbUp.Engine.Output;

namespace Deskizr.Migrations;

public static class MigrationRunner
{
    /// <summary>Brings the database of the connection string to the current schema. The database exists already: creating it is the deployment's, or the test fixture's.</summary>
    public static DatabaseUpgradeResult Run(string connectionString, IUpgradeLog? log = null)
    {
        var builder = DeployChanges.To
            .SqlDatabase(connectionString)
            .WithScriptsEmbeddedInAssembly(typeof(MigrationRunner).Assembly, name => name.EndsWith(".sql", StringComparison.Ordinal))
            .WithTransactionPerScript();
        builder = log is null ? builder.LogToNowhere() : builder.LogTo(log);
        return builder.Build().PerformUpgrade();
    }
}
