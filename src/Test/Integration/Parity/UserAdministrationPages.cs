using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.Playwright;

namespace Deskizr.Test.Integration.Parity;

/// <summary>What both classes of P-020's parity tests share: the selectors both applications agree on, the sign-in, the restore.</summary>
internal static class UserAdministrationPages
{
    public const string RowLinks = "main table tr.clickable td:first-child a";
    public const string RowRoles = "main table tr.clickable td:nth-child(2) li";
    public const string RowLocks = "main table tr.clickable td:nth-child(3) i";
    public const string Save = "main button.btn-success";
    public const string DeleteLink = "main .panel-footer a.btn-danger";
    public const string DeleteConfirm = "#delete-confirm .modal-footer .btn-primary";

    /// <summary>The demo users as the demo data has them, the other users and their notification settings removed.</summary>
    private const string RestoreSql = """
        DECLARE @keep TABLE (Id nvarchar(128), UserName nvarchar(256), DisplayName nvarchar(100), RoleName nvarchar(256));
        INSERT INTO @keep VALUES
            (N'64165817-9cb5-472f-8bfb-6a35ca54be6a', N'admin@example.com', N'Admin User', N'TdAdministrators'),
            (N'72bdddfb-805a-4883-94b9-aa494f5f52dc', N'staff@example.com', N'HelpDesk User', N'TdHelpDeskUsers'),
            (N'17f78f38-fa68-445f-90de-38896140db28', N'user@example.com', N'Regular User', N'TdInternalUsers');
        IF OBJECT_ID(N'notifications.PushNotificationDestinations', N'U') IS NOT NULL
            EXEC (N'DELETE FROM notifications.PushNotificationDestinations WHERE SubscriberId NOT IN (SELECT Id FROM dbo.IdentityUsers WHERE Id IN (N''64165817-9cb5-472f-8bfb-6a35ca54be6a'', N''72bdddfb-805a-4883-94b9-aa494f5f52dc'', N''17f78f38-fa68-445f-90de-38896140db28''));
                DELETE FROM notifications.SubscriberPushNotificationSettings WHERE SubscriberId NOT IN (SELECT Id FROM dbo.IdentityUsers WHERE Id IN (N''64165817-9cb5-472f-8bfb-6a35ca54be6a'', N''72bdddfb-805a-4883-94b9-aa494f5f52dc'', N''17f78f38-fa68-445f-90de-38896140db28''));');
        DELETE FROM dbo.IdentityUsers WHERE Id NOT IN (SELECT Id FROM @keep);
        UPDATE u SET UserName = k.UserName, Email = k.UserName, DisplayName = k.DisplayName, LockoutEndDateUtc = NULL, AccessFailedCount = 0
            FROM dbo.IdentityUsers u JOIN @keep k ON k.Id = u.Id;
        DELETE FROM dbo.IdentityUserRoles WHERE UserId IN (SELECT Id FROM @keep);
        INSERT INTO dbo.IdentityUserRoles (UserId, RoleId) SELECT k.Id, r.Id FROM @keep k JOIN dbo.IdentityRoles r ON r.Name = k.RoleName;
        """;

    public static string Choices(ParitySelectors selectors) => string.Format(CultureInfo.InvariantCulture, selectors.SettingsChoiceTexts, "userroles");

    public static string ChoiceItems(ParitySelectors selectors) => string.Format(CultureInfo.InvariantCulture, selectors.SettingsChoices, "userroles");

    public static string Input(ParitySelectors selectors) => string.Format(CultureInfo.InvariantCulture, selectors.SettingsInput, "userroles");

    public static Regex Exactly(string text) => new($@"^\s*{Regex.Escape(text)}\s*$");

    public static Task RestoreAsync(ParityFixture fixture) => ExecuteAsync(fixture, RestoreSql);

    public static async Task<IPage> AdministratorPageAsync(ParityFixture fixture)
    {
        var page = await fixture.NewPageAsync();
        await page.GotoAsync("user/sign-in");
        await page.Locator(fixture.Selectors.SignInUserNameOrEmail).FillAsync("admin@example.com");
        await page.Locator(fixture.Selectors.SignInPassword).FillAsync("123456");
        await page.Locator(fixture.Selectors.SignInSubmit).ClickAsync();
        await Assertions.Expect(page).ToHaveURLAsync(fixture.BaseUrl.ToString());
        await Assertions.Expect(page.Locator(fixture.Selectors.UserMenuToggle)).ToBeVisibleAsync();
        return page;
    }

    /// <summary>Fills the new user form and sends it.</summary>
    public static async Task CreateAsync(IPage page, string userName, string email, string displayName)
    {
        await page.Locator("#UserName").FillAsync(userName);
        await page.Locator("#Email").FillAsync(email);
        await page.Locator("#Password").FillAsync("Secret-12");
        await page.Locator("#ConfirmPassword").FillAsync("Secret-12");
        await page.Locator("#DisplayName").FillAsync(displayName);
        await page.Locator(Save).ClickAsync();
    }

    /// <summary>
    /// The lines of the query once it gives any, within 30 seconds: the original writes the notification settings in the background, and
    /// its notification context creates their tables on its first use.
    /// </summary>
    public static async Task<List<string>> WaitForLinesAsync(ParityFixture fixture, string sql)
    {
        var deadline = DateTime.UtcNow.AddSeconds(30);
        var lines = await LinesOrNoneAsync(fixture, sql);
        while (lines.Count == 0 && DateTime.UtcNow < deadline)
        {
            await Task.Delay(200);
            lines = await LinesOrNoneAsync(fixture, sql);
        }

        return lines;
    }

    private static async Task<List<string>> LinesOrNoneAsync(ParityFixture fixture, string sql)
    {
        try
        {
            return await LinesAsync(fixture, sql);
        }
        catch (SqlException)
        {
            return [];
        }
    }

    public static async Task<List<string>> LinesAsync(ParityFixture fixture, string sql)
    {
        await using var connection = new SqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await using var reader = await command.ExecuteReaderAsync();
        var lines = new List<string>();
        while (await reader.ReadAsync())
        {
            lines.Add(reader.GetString(0));
        }

        return lines;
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
