using Microsoft.Data.SqlClient;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>What the seed tests share: a start of the API with settings, and SQL on the test class's database.</summary>
internal static class SeedDatabase
{
    /// <summary>Starts the API once on the test class's database with <paramref name="settings"/>, and stops it.</summary>
    public static async Task StartAsync<TTestClass>(ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TTestClass> api, params (string Key, string Value)[] settings)
        where TTestClass : class
    {
        await using var started = api.WithWebHostBuilder(builder =>
        {
            foreach (var (key, value) in settings)
            {
                builder.UseSetting(key, value);
            }
        });
        _ = started.Server;
    }

    public static async Task<List<string>> LinesAsync<TTestClass>(ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TTestClass> api, string sql)
        where TTestClass : class
    {
        await using var connection = new SqlConnection(api.ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();
        var lines = new List<string>();
        while (await reader.ReadAsync())
        {
            lines.Add(reader.GetString(0));
        }

        return lines;
    }

    public static async Task ExecuteAsync<TTestClass>(ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TTestClass> api, string sql)
        where TTestClass : class
    {
        await using var connection = new SqlConnection(api.ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
