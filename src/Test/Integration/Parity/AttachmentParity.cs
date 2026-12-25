using Microsoft.Data.SqlClient;
using Microsoft.Playwright;

namespace Deskizr.Test.Integration.Parity;

/// <summary>What both attachment parity classes share: the demo users, sign-in, and the same SQL on both.</summary>
internal static class AttachmentParity
{
    public const string Staff = "staff@example.com";
    public const string Admin = "admin@example.com";
    private const string DemoPassword = "123456";

    /// <summary>A page signed in as <paramref name="userName"/>, waited for until the account menu shows.</summary>
    public static async Task<IPage> SignedInPageAsync(ParityFixture fixture, string userName)
    {
        var page = await fixture.NewPageAsync();
        await page.GotoAsync("user/sign-in");
        await page.Locator(fixture.Selectors.SignInUserNameOrEmail).FillAsync(userName);
        await page.Locator(fixture.Selectors.SignInPassword).FillAsync(DemoPassword);
        await page.Locator(fixture.Selectors.SignInSubmit).ClickAsync();
        await Assertions.Expect(page).ToHaveURLAsync(fixture.BaseUrl.ToString());
        await Assertions.Expect(page.Locator(fixture.Selectors.UserMenuToggle)).ToBeVisibleAsync();
        return page;
    }

    public static async Task<int> TicketIdAsync(ParityFixture fixture, string title)
    {
        await using var connection = new SqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT TicketId FROM dbo.Tickets WHERE Title = @title;";
        command.Parameters.AddWithValue("@title", title);
        return (int)(await command.ExecuteScalarAsync())!;
    }

    public static async Task<int> EventCountAsync(ParityFixture fixture, int id)
    {
        await using var connection = new SqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM dbo.TicketEvents WHERE TicketId = @id;";
        command.Parameters.AddWithValue("@id", id);
        return (int)(await command.ExecuteScalarAsync())!;
    }

    public static async Task ExecuteAsync(ParityFixture fixture, string sql)
    {
        await using var connection = new SqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }
}
