using Deskizr.Test.Integration.Parity;
using Microsoft.Data.SqlClient;

namespace Deskizr.Test.Integration.DesignSystem;

/// <summary>
/// The running Deskizr's database, for the data only a browser test needs (spec DesignSystem, The design pages test): made in a test's
/// set-up and taken away in its clean-up, so the parity tests that share the start see the demo data as it was.
/// </summary>
public static class DemoDatabase
{
    /// <summary>The list settings of every user gone: each starts on the default lists again.</summary>
    public const string ForgetListSettings = "DELETE FROM dbo.UserSettings;";

    public static async Task ExecuteAsync(ParityFixture fixture, string sql)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        await using var connection = new SqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }
}
