using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.Playwright;
using Shouldly;

namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// Roadmap item P-023: the push notification settings, for administrators. Original:
/// <c>TicketDesk.Web.Client/Controllers/PushNotificationSettingsController.cs</c> (<c>/admin/push-notification-settings</c>, its provider list
/// and <c>configure-provider</c>), <c>Views/PushNotificationSettings/</c>, <c>TicketDesk.PushNotifications/Model/ApplicationPushNotificationSetting.cs</c>
/// and the providers' configurations (<c>Delivery/SmtpDeliveryProviderConfiguration.cs</c>). Both applications run out of demo mode (the page
/// shows only an alert in demo mode, <see cref="NotificationSettingsDemoParityTests"/>); the forms post JSON to the API on the port (DEV-7);
/// a stored secret is not written back into the page on the port (DEV-19). The fields carry the same ids on both. Each test puts back the
/// default settings, with the same SQL on both.
/// </summary>
[Collection(UploadParityGroup.Name)]
public sealed class NotificationSettingsParityTests(UploadParityFixture fixture) : IAsyncLifetime
{
    private const string DemoPassword = "123456";
    private const string Save = "main button.btn-success";
    private const string SmtpPrefix = "TicketDesk.PushNotifications.Delivery.SmtpDeliveryProvider, TicketDesk.PushNotifications";

    /// <summary>The original's default settings, as it stores them (<c>ApplicationPushNotificationSetting.cs:29-41</c>), and no site root URL.</summary>
    private const string RestoreSql = """
        UPDATE notifications.ApplicationPushNotificationSettings SET PushNotificationSettingsJson =
            N'{"DeliveryProviderSettings":[],"IsEnabled":false,"IsBackgroundQueueEnabled":true,"DeliveryIntervalMinutes":2,"RetryAttempts":5,"RetryIntervalMinutes":2,"AntiNoiseSettings":{"IsConsolidationEnabled":true,"InitialConsolidationDelayMinutes":2,"MaxConsolidationDelayMinutes":10,"ExcludeSubscriberEvents":true},"BroadcastSettings":{"BroadcastMode":0,"IsBroadcastEnabled":true,"SendToCustomEmailAddress":null,"SendToCustomEmailDisplayName":null}}'
        WHERE ApplicationName = N'TicketDesk';
        UPDATE dbo.ApplicationSettings SET ClientSettingsJson = N'{"Settings":{}}' WHERE ApplicationName = N'TicketDesk';
        """;

    private ParitySelectors S => fixture.Selectors;

    /// <summary>The root URL the page offers as the current one: the application's own address, without its last slash.</summary>
    private string CurrentRoot => fixture.BaseUrl.ToString().TrimEnd('/');

    public Task InitializeAsync() => ExecuteAsync(RestoreSql);

    public Task DisposeAsync() => ExecuteAsync(RestoreSql);

    /// <summary>
    /// The administrator menu's "Push Notification Settings" opens the page with the stored settings (the defaults): both delivery
    /// providers off, each with its Configure link; notifications off; the delivery and retry values; the new ticket broadcast to all
    /// staff; the anti-noise values. The site root URL shows the stored one, and the button puts the current root URL in its place.
    /// </summary>
    [Fact]
    [Trait("Item", "P-023")]
    public async Task The_page_shows_the_stored_settings()
    {
        await ExecuteAsync("""UPDATE dbo.ApplicationSettings SET ClientSettingsJson = N'{"Settings":{"DefaultSiteRootUrl":"https://help.example.com"}}';""");
        var page = await AdministratorPageAsync();

        await page.Locator(S.AdminMenuToggle).ClickAsync();
        await page.Locator(S.AdminMenuLinks).GetByText("Push Notification Settings", new() { Exact = true }).ClickAsync();

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "admin/push-notification-settings").ToString());
        await Assertions.Expect(page).ToHaveTitleAsync(new Regex("Push Notification Settings"));
        await Assertions.Expect(page.Locator("main legend")).ToHaveTextAsync(new Regex(@"^\s*Push notification settings\s*$"));
        await Assertions.Expect(page.Locator("main h2.panel-title")).ToHaveTextAsync(["Delivery providers", "General settings", "New Ticket Notifications", "Anti-noise settings"]);
        await Assertions.Expect(page.Locator("main label.control-label")).ToHaveTextAsync(
        [
            new Regex(@"^\s*SendGrid Provider \(Email\)\s*$"),
            new Regex(@"^\s*SMTP Provider \(Email\)\s*$"),
            new Regex(@"^\s*Notifications Enabled\s*$"),
            new Regex(@"^\s*Enable background notification queues\s*$"),
            new Regex(@"^\s*Site Root Url\s*$"),
            new Regex(@"^\s*Delivery Attempt Interval \(minutes\)\s*$"),
            new Regex(@"^\s*Number of Retry Attempts\s*$"),
            new Regex(@"^\s*Initial Retry Interval \(minutes\)\s*$"),
            new Regex(@"^\s*New Ticket Notificatons Enabled\s*$"),
            new Regex(@"^\s*Broadcast Mode\s*$"),
            new Regex(@"^\s*To Email Display Name\s*$"),
            new Regex(@"^\s*To Email Address\s*$"),
            new Regex(@"^\s*Exclude subscriber's own events\s*$"),
            new Regex(@"^\s*Consolidate notifications\s*$"),
            new Regex(@"^\s*Initial consolidation delay \(minutes\)\s*$"),
            new Regex(@"^\s*Maximum consolidation delay \(minutes\)\s*$"),
        ]);
        await Assertions.Expect(page.Locator("#SmtpDeliveryProvider_IsEnabled")).Not.ToBeCheckedAsync();
        await Assertions.Expect(page.Locator("#SmtpDeliveryProvider_IsEnabled")).ToBeDisabledAsync();
        await Assertions.Expect(page.Locator("#SendGridDeliveryProvider_IsEnabled")).Not.ToBeCheckedAsync();
        await Assertions.Expect(page.Locator("main a").GetByText("Configure")).ToHaveCountAsync(2);
        await Assertions.Expect(page.Locator("#IsEnabled")).Not.ToBeCheckedAsync();
        await Assertions.Expect(page.Locator("#IsBackgroundQueueEnabled")).ToBeCheckedAsync();
        await Assertions.Expect(page.Locator("#siteRootUrl")).ToHaveValueAsync("https://help.example.com");
        await Assertions.Expect(page.Locator("#DeliveryIntervalMinutes")).ToHaveValueAsync("2");
        await Assertions.Expect(page.Locator("#RetryAttempts")).ToHaveValueAsync("5");
        await Assertions.Expect(page.Locator("#RetryIntervalMinutes")).ToHaveValueAsync("2");
        await Assertions.Expect(page.Locator("#BroadcastSettings_IsBroadcastEnabled")).ToBeCheckedAsync();
        await Assertions.Expect(page.Locator("#BroadcastSettings_BroadcastMode option:checked")).ToHaveTextAsync("Send to all administrators and help desk staff");
        await Assertions.Expect(page.Locator("#BroadcastSettings_SendToCustomEmailDisplayName")).ToHaveValueAsync(string.Empty);
        await Assertions.Expect(page.Locator("#BroadcastSettings_SendToCustomEmailAddress")).ToHaveValueAsync(string.Empty);
        await Assertions.Expect(page.Locator("#AntiNoiseSettings_ExcludeSubscriberEvents")).ToBeCheckedAsync();
        await Assertions.Expect(page.Locator("#AntiNoiseSettings_IsConsolidationEnabled")).ToBeCheckedAsync();
        await Assertions.Expect(page.Locator("#AntiNoiseSettings_InitialConsolidationDelayMinutes")).ToHaveValueAsync("2");
        await Assertions.Expect(page.Locator("#AntiNoiseSettings_MaxConsolidationDelayMinutes")).ToHaveValueAsync("10");
        await Assertions.Expect(page.Locator("main .alert")).ToHaveCountAsync(0);

        await page.Locator("#useCurrentUrlButton").ClickAsync();

        await Assertions.Expect(page.Locator("#siteRootUrl")).ToHaveValueAsync(CurrentRoot);
    }

    /// <summary>
    /// A save stores every value of the form, the site root URL without its last slash in the application settings, keeps the providers,
    /// and shows the page again with what was saved and "Settings saved!"; notifications on with no provider enabled shows that one must be.
    /// </summary>
    [Fact]
    [Trait("Item", "P-023")]
    public async Task A_save_stores_the_settings_and_shows_the_page_again()
    {
        var page = await AdministratorPageAsync();
        await page.GotoAsync("admin/push-notification-settings");
        await Assertions.Expect(page.Locator("#DeliveryIntervalMinutes")).ToHaveValueAsync("2");

        await page.Locator("#IsEnabled").CheckAsync();
        await page.Locator("#IsBackgroundQueueEnabled").UncheckAsync();
        await page.Locator("#siteRootUrl").FillAsync("https://help.example.com/");
        await page.Locator("#DeliveryIntervalMinutes").FillAsync("5");
        await page.Locator("#RetryAttempts").FillAsync("3");
        await page.Locator("#RetryIntervalMinutes").FillAsync("4");
        await page.Locator("#BroadcastSettings_BroadcastMode").SelectOptionAsync(new SelectOptionValue { Label = "Send to specified email address" });
        await page.Locator("#BroadcastSettings_SendToCustomEmailDisplayName").FillAsync("Help Desk");
        await page.Locator("#BroadcastSettings_SendToCustomEmailAddress").FillAsync("helpdesk@example.com");
        await page.Locator("#AntiNoiseSettings_ExcludeSubscriberEvents").UncheckAsync();
        await page.Locator("#AntiNoiseSettings_IsConsolidationEnabled").UncheckAsync();
        await page.Locator("#AntiNoiseSettings_InitialConsolidationDelayMinutes").FillAsync("3");
        await page.Locator("#AntiNoiseSettings_MaxConsolidationDelayMinutes").FillAsync("12");
        await page.Locator(Save).ClickAsync();

        await Assertions.Expect(page.Locator("main .alert-success")).ToContainTextAsync("Settings saved!");
        await Assertions.Expect(page.Locator("main .alert-danger")).ToHaveTextAsync("At least one provider must be enabled in order for messages to be sent.");
        await Assertions.Expect(page.Locator("#IsEnabled")).ToBeCheckedAsync();
        await Assertions.Expect(page.Locator("#siteRootUrl")).ToHaveValueAsync("https://help.example.com");
        await Assertions.Expect(page.Locator("#DeliveryIntervalMinutes")).ToHaveValueAsync("5");
        await Assertions.Expect(page.Locator("#BroadcastSettings_BroadcastMode option:checked")).ToHaveTextAsync("Send to specified email address");
        page.Url.ShouldBe(new Uri(fixture.BaseUrl, "admin/push-notification-settings").ToString());
        (await LinesAsync("""
            SELECT CONCAT(JSON_VALUE(s, '$.IsEnabled'), '|', JSON_VALUE(s, '$.IsBackgroundQueueEnabled'), '|', JSON_VALUE(s, '$.DeliveryIntervalMinutes'),
                '|', JSON_VALUE(s, '$.RetryAttempts'), '|', JSON_VALUE(s, '$.RetryIntervalMinutes'),
                '|', JSON_VALUE(s, '$.BroadcastSettings.IsBroadcastEnabled'), '|', JSON_VALUE(s, '$.BroadcastSettings.BroadcastMode'),
                '|', JSON_VALUE(s, '$.BroadcastSettings.SendToCustomEmailAddress'), '|', JSON_VALUE(s, '$.BroadcastSettings.SendToCustomEmailDisplayName'),
                '|', JSON_VALUE(s, '$.AntiNoiseSettings.ExcludeSubscriberEvents'), '|', JSON_VALUE(s, '$.AntiNoiseSettings.IsConsolidationEnabled'),
                '|', JSON_VALUE(s, '$.AntiNoiseSettings.InitialConsolidationDelayMinutes'), '|', JSON_VALUE(s, '$.AntiNoiseSettings.MaxConsolidationDelayMinutes'),
                '|', JSON_QUERY(s, '$.DeliveryProviderSettings'),
                '|', (SELECT JSON_VALUE(ClientSettingsJson, '$.Settings.DefaultSiteRootUrl') FROM dbo.ApplicationSettings WHERE ApplicationName = N'TicketDesk'))
            FROM (SELECT PushNotificationSettingsJson AS s FROM notifications.ApplicationPushNotificationSettings WHERE ApplicationName = N'TicketDesk') x;
            """)).ShouldBe(["true|false|5|3|4|true|1|helpdesk@example.com|Help Desk|false|false|3|12|[]|https://help.example.com"]);
    }

    /// <summary>A custom broadcast address that is no e-mail address is refused: nothing is saved and "Settings saved!" is not shown.</summary>
    [Fact]
    [Trait("Item", "P-023")]
    public async Task A_custom_address_that_is_no_email_address_saves_nothing()
    {
        var page = await AdministratorPageAsync();
        await page.GotoAsync("admin/push-notification-settings");
        await Assertions.Expect(page.Locator("#DeliveryIntervalMinutes")).ToHaveValueAsync("2");

        await page.Locator("#DeliveryIntervalMinutes").FillAsync("7");
        await page.Locator("#BroadcastSettings_SendToCustomEmailAddress").FillAsync("not an address");
        await page.Locator(Save).ClickAsync();
        await page.WaitForTimeoutAsync(3000);

        await Assertions.Expect(page.Locator("main .alert-success")).ToHaveCountAsync(0);
        (await LinesAsync("SELECT JSON_VALUE(PushNotificationSettingsJson, '$.DeliveryIntervalMinutes') FROM notifications.ApplicationPushNotificationSettings;")).ShouldBe(["2"]);
    }

    /// <summary>A number left empty is refused with its field's message, and nothing is saved.</summary>
    [Fact]
    [Trait("Item", "P-023")]
    public async Task A_number_left_empty_is_refused_with_its_message()
    {
        var page = await AdministratorPageAsync();
        await page.GotoAsync("admin/push-notification-settings");
        await Assertions.Expect(page.Locator("#RetryAttempts")).ToHaveValueAsync("5");

        await page.Locator("#DeliveryIntervalMinutes").FillAsync("7");
        await page.Locator("#RetryAttempts").FillAsync(string.Empty);
        await page.Locator(Save).ClickAsync();

        await Assertions.Expect(page.Locator("main .field-validation-error")).ToHaveTextAsync(["The Number of Retry Attempts field is required."]);
        await Assertions.Expect(page.Locator("main .alert-success")).ToHaveCountAsync(0);
        (await LinesAsync("SELECT JSON_VALUE(PushNotificationSettingsJson, '$.DeliveryIntervalMinutes') FROM notifications.ApplicationPushNotificationSettings;")).ShouldBe(["2"]);
    }

    /// <summary>A site root URL that is no URL is refused with the page's message (<c>Index.cshtml:33-39, 121-138</c>), and nothing is saved.</summary>
    [Fact]
    [Trait("Item", "P-023")]
    public async Task A_site_root_that_is_no_url_is_refused_with_its_message()
    {
        var page = await AdministratorPageAsync();
        await page.GotoAsync("admin/push-notification-settings");
        await Assertions.Expect(page.Locator("#DeliveryIntervalMinutes")).ToHaveValueAsync("2");

        await page.Locator("#DeliveryIntervalMinutes").FillAsync("7");
        await page.Locator("#siteRootUrl").FillAsync("help desk");
        await page.Locator(Save).ClickAsync();

        await Assertions.Expect(page.Locator("main .field-validation-error")).ToHaveTextAsync(
            ["The url is invalid. If you are trying to use localhost for testing, specify the loopback IP address instead (http://127.0.0.1:80)"]);
        await Assertions.Expect(page.Locator("main .alert-success")).ToHaveCountAsync(0);
        (await LinesAsync("SELECT JSON_VALUE(PushNotificationSettingsJson, '$.DeliveryIntervalMinutes') FROM notifications.ApplicationPushNotificationSettings;")).ShouldBe(["2"]);
    }

    /// <summary>
    /// A save with the site root URL left empty stores it empty (<c>PushNotificationSettingsController.cs:63</c>); the page shown again then
    /// offers the current root URL in its place (<c>PushNotificationSettingsController.cs:167-175</c>).
    /// </summary>
    [Fact]
    [Trait("Item", "P-023")]
    public async Task An_empty_site_root_url_is_stored_empty_and_the_current_one_is_offered()
    {
        await ExecuteAsync("""UPDATE dbo.ApplicationSettings SET ClientSettingsJson = N'{"Settings":{"DefaultSiteRootUrl":"https://help.example.com"}}';""");
        var page = await AdministratorPageAsync();
        await page.GotoAsync("admin/push-notification-settings");
        await Assertions.Expect(page.Locator("#siteRootUrl")).ToHaveValueAsync("https://help.example.com");

        await page.Locator("#siteRootUrl").FillAsync(string.Empty);
        await page.Locator(Save).ClickAsync();

        await Assertions.Expect(page.Locator("main .alert-success")).ToContainTextAsync("Settings saved!");
        await Assertions.Expect(page.Locator("#siteRootUrl")).ToHaveValueAsync(CurrentRoot);
        (await LinesAsync("SELECT JSON_VALUE(ClientSettingsJson, '$.Settings.DefaultSiteRootUrl') FROM dbo.ApplicationSettings;")).ShouldBe([string.Empty]);
    }

    /// <summary>
    /// The SMTP provider's Configure link opens its form with the defaults; a save stores its configuration, enables it and goes back to the
    /// settings, where it shows enabled. Opened again, the form shows the stored values, but the password field is empty on the port where
    /// the original writes the stored password into it (DEV-19); saved again with it as each shows it, the stored password stays.
    /// </summary>
    [Fact]
    [Trait("Item", "P-023")]
    public async Task Configuring_smtp_stores_and_enables_it()
    {
        var page = await AdministratorPageAsync();
        await page.GotoAsync("admin/push-notification-settings");
        await page.Locator("main .form-group").Filter(new() { HasText = "SMTP Provider (Email)" }).Locator("a").GetByText("Configure").ClickAsync();

        await Assertions.Expect(page.Locator("main legend")).ToHaveTextAsync(new Regex(@"^\s*Push notification settings\s*$"));
        await Assertions.Expect(page.Locator("main h2.panel-title")).ToHaveTextAsync(new Regex(@"^\s*SMTP Provider \(Email\)\s*$"));
        await Assertions.Expect(page.Locator("main label.control-label")).ToHaveTextAsync(
        [
            new Regex(@"^\s*Provider\s*$"),
            new Regex(@"^\s*SMTP Server Name\s*$"),
            new Regex(@"^\s*SMTP Port\s*$"),
            new Regex(@"^\s*Enable SSL\s*$"),
            new Regex(@"^\s*SMTP User Name\s*$"),
            new Regex(@"^\s*SMTP Password\s*$"),
            new Regex(@"^\s*SMTP From Address\s*$"),
            new Regex(@"^\s*SMTP From Display Name\s*$"),
        ]);
        await Assertions.Expect(page.Locator("#IsEnabled")).Not.ToBeCheckedAsync();
        await Assertions.Expect(page.Locator("#SmtpServer")).ToHaveValueAsync("localhost");
        await Assertions.Expect(page.Locator("#SmtpPort")).ToHaveValueAsync("25");
        await Assertions.Expect(page.Locator("#EnableSsl")).Not.ToBeCheckedAsync();
        await Assertions.Expect(page.Locator("#SmtpPassword")).ToHaveAttributeAsync("type", "password");
        await Assertions.Expect(page.Locator("#SmtpFromAddress")).ToHaveValueAsync(string.Empty);
        await Assertions.Expect(page.Locator("#SmtpFromDisplayName")).ToHaveValueAsync("TicketDesk");

        await page.Locator("#IsEnabled").CheckAsync();
        await page.Locator("#SmtpServer").FillAsync("mail.example.com");
        await page.Locator("#SmtpPort").FillAsync("587");
        await page.Locator("#EnableSsl").CheckAsync();
        await page.Locator("#SmtpUserName").FillAsync("mailer");
        await page.Locator("#SmtpPassword").FillAsync("Sm7p-pass");
        await page.Locator("#SmtpFromAddress").FillAsync("helpdesk@example.com");
        await page.Locator(Save).ClickAsync();

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "admin/push-notification-settings").ToString());
        await Assertions.Expect(page.Locator("#SmtpDeliveryProvider_IsEnabled")).ToBeCheckedAsync();
        await Assertions.Expect(page.Locator("#SendGridDeliveryProvider_IsEnabled")).Not.ToBeCheckedAsync();
        (await SmtpAsync()).ShouldBe(["true|mail.example.com|587|true|mailer|Sm7p-pass|helpdesk@example.com|TicketDesk"]);

        await page.Locator("main .form-group").Filter(new() { HasText = "SMTP Provider (Email)" }).Locator("a").GetByText("Configure").ClickAsync();
        await Assertions.Expect(page.Locator("#SmtpServer")).ToHaveValueAsync("mail.example.com");
        await Assertions.Expect(page.Locator("#IsEnabled")).ToBeCheckedAsync();
        await Assertions.Expect(page.Locator("#EnableSsl")).ToBeCheckedAsync();
        await Assertions.Expect(page.Locator("#SmtpPassword")).ToHaveValueAsync(fixture.Application == ParityApplication.Original ? "Sm7p-pass" : string.Empty); // DEV-19
        await page.Locator("#SmtpFromDisplayName").FillAsync("Help Desk");
        await page.Locator(Save).ClickAsync();

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "admin/push-notification-settings").ToString());
        (await SmtpAsync()).ShouldBe(["true|mail.example.com|587|true|mailer|Sm7p-pass|helpdesk@example.com|Help Desk"]);
    }

    /// <summary>The SMTP form refuses an empty server name and from address with each field's message, and saves nothing.</summary>
    [Fact]
    [Trait("Item", "P-023")]
    public async Task The_smtp_form_refuses_empty_required_fields()
    {
        var page = await AdministratorPageAsync();
        await page.GotoAsync("admin/push-notification-settings");
        await page.Locator("main .form-group").Filter(new() { HasText = "SMTP Provider (Email)" }).Locator("a").GetByText("Configure").ClickAsync();
        await Assertions.Expect(page.Locator("#SmtpServer")).ToHaveValueAsync("localhost");

        await page.Locator("#IsEnabled").CheckAsync();
        await page.Locator("#SmtpServer").FillAsync(string.Empty);
        await page.Locator(Save).ClickAsync();

        await Assertions.Expect(page.Locator("main .field-validation-error")).ToHaveTextAsync(["The SMTP Server Name field is required.", "The SMTP From Address field is required."]);
        await Assertions.Expect(page.Locator("main legend")).ToHaveTextAsync(new Regex(@"^\s*Push notification settings\s*$"));
        (await LinesAsync("SELECT JSON_QUERY(PushNotificationSettingsJson, '$.DeliveryProviderSettings') FROM notifications.ApplicationPushNotificationSettings;")).ShouldBe(["[]"]);
    }

    private Task<List<string>> SmtpAsync() => LinesAsync($"""
        SELECT CONCAT(JSON_VALUE(p.value, '$.IsEnabled'), '|', JSON_VALUE(p.value, '$.ProviderConfigurationData.SmtpServer'),
            '|', JSON_VALUE(p.value, '$.ProviderConfigurationData.SmtpPort'), '|', JSON_VALUE(p.value, '$.ProviderConfigurationData.EnableSsl'),
            '|', JSON_VALUE(p.value, '$.ProviderConfigurationData.SmtpUserName'), '|', JSON_VALUE(p.value, '$.ProviderConfigurationData.SmtpPassword'),
            '|', JSON_VALUE(p.value, '$.ProviderConfigurationData.SmtpFromAddress'), '|', JSON_VALUE(p.value, '$.ProviderConfigurationData.SmtpFromDisplayName'))
        FROM notifications.ApplicationPushNotificationSettings s
        CROSS APPLY OPENJSON(s.PushNotificationSettingsJson, '$.DeliveryProviderSettings') p
        WHERE JSON_VALUE(p.value, '$.ProviderAssemblyQualifiedName') LIKE N'{SmtpPrefix}%';
        """);

    private async Task<IPage> AdministratorPageAsync()
    {
        var page = await fixture.NewPageAsync();
        await page.GotoAsync("user/sign-in");
        await page.Locator(S.SignInUserNameOrEmail).FillAsync("admin@example.com");
        await page.Locator(S.SignInPassword).FillAsync(DemoPassword);
        await page.Locator(S.SignInSubmit).ClickAsync();
        await Assertions.Expect(page).ToHaveURLAsync(fixture.BaseUrl.ToString());
        await Assertions.Expect(page.Locator(S.UserMenuToggle)).ToBeVisibleAsync();
        return page;
    }

    private async Task<List<string>> LinesAsync(string sql)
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

    private async Task ExecuteAsync(string sql)
    {
        await using var connection = new SqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }
}

/// <summary>Roadmap item P-023 in demo mode: the page shows only the demo mode alert (<c>Views/PushNotificationSettings/Index.cshtml:50-57</c>).</summary>
[Collection(ParityGroup.Name)]
public sealed class NotificationSettingsDemoParityTests(ParityFixture fixture)
{
    [Fact]
    [Trait("Item", "P-023")]
    public async Task In_demo_mode_the_page_shows_only_the_demo_alert()
    {
        var S = fixture.Selectors;
        var page = await fixture.NewPageAsync();
        await page.GotoAsync("user/sign-in");
        await page.Locator(S.SignInUserNameOrEmail).FillAsync("admin@example.com");
        await page.Locator(S.SignInPassword).FillAsync("123456");
        await page.Locator(S.SignInSubmit).ClickAsync();
        await Assertions.Expect(page).ToHaveURLAsync(fixture.BaseUrl.ToString());
        await Assertions.Expect(page.Locator(S.UserMenuToggle)).ToBeVisibleAsync();

        await page.GotoAsync("admin/push-notification-settings");

        await Assertions.Expect(page.Locator("main .alert-warning")).ToHaveTextAsync(
            new Regex(@"^\s*TicketDesk is running demo mode\. Push notifications are disabled\.\s*To turn off demo mode, please change the setting in application configuration\.\s*$"));
        await Assertions.Expect(page.Locator("main legend")).ToHaveTextAsync(new Regex(@"^\s*Push notification settings\s*$"));
        await Assertions.Expect(page.Locator("main form")).ToHaveCountAsync(0);
    }
}
