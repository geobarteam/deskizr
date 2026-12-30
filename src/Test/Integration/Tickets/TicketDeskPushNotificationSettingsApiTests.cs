using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Deskizr.Application.Tickets.Infrastructure;
using Deskizr.Contracts.Tickets;
using Deskizr.Contracts.Users;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// Roadmap item P-023 on the API, through its real entry point and container on a real database the demo data was seeded into: the push
/// notification settings (<c>TicketDesk.Web.Client/Controllers/PushNotificationSettingsController.cs</c>), for administrators only, the
/// forms posted as JSON (DEV-7), a stored secret never answered (DEV-19). The in-process twin of <c>NotificationSettingsParityTests</c>,
/// for the mutation check. The API runs out of demo mode, after a start in demo mode seeded the demo data; every test starts from the
/// default settings.
/// </summary>
public sealed class TicketDeskPushNotificationSettingsApiTests(ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskPushNotificationSettingsApiTests> api)
    : IClassFixture<ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskPushNotificationSettingsApiTests>>, IAsyncLifetime
{
    private const string Admin = "admin@example.com";
    private const string Address = "/api/admin/push-notification-settings";
    private const string Smtp = "TicketDesk.PushNotifications.Delivery.SmtpDeliveryProvider, TicketDesk.PushNotifications, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null";
    private const string SendGrid = "TicketDesk.PushNotifications.Delivery.SendGridDeliveryProvider, TicketDesk.PushNotifications, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null";

    private const string DefaultJson =
        """{"DeliveryProviderSettings":[],"IsEnabled":false,"IsBackgroundQueueEnabled":true,"DeliveryIntervalMinutes":2,"RetryAttempts":5,"RetryIntervalMinutes":2,"AntiNoiseSettings":{"IsConsolidationEnabled":true,"InitialConsolidationDelayMinutes":2,"MaxConsolidationDelayMinutes":10,"ExcludeSubscriberEvents":true},"BroadcastSettings":{"BroadcastMode":0,"IsBroadcastEnabled":true,"SendToCustomEmailAddress":null,"SendToCustomEmailDisplayName":null}}""";

    private const string StoredSmtpJson =
        """{"DeliveryProviderSettings":[{"ProviderAssemblyQualifiedName":"TicketDesk.PushNotifications.Delivery.SmtpDeliveryProvider, TicketDesk.PushNotifications, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null","IsEnabled":true,"ProviderConfigurationData":{"SmtpServer":"mail.example.com","SmtpPort":587,"EnableSsl":true,"SmtpUserName":"mailer","SmtpPassword":"Sm7p-pass","SmtpFromAddress":"helpdesk@example.com","SmtpFromDisplayName":"TicketDesk"}}],"IsEnabled":true,"IsBackgroundQueueEnabled":false,"DeliveryIntervalMinutes":5,"RetryAttempts":3,"RetryIntervalMinutes":4,"AntiNoiseSettings":{"IsConsolidationEnabled":false,"InitialConsolidationDelayMinutes":3,"MaxConsolidationDelayMinutes":12,"ExcludeSubscriberEvents":false},"BroadcastSettings":{"BroadcastMode":1,"IsBroadcastEnabled":false,"SendToCustomEmailAddress":"desk@example.com","SendToCustomEmailDisplayName":"Desk"}}""";

    private static readonly string s_restoreSql = $$$"""
        DELETE FROM notifications.ApplicationPushNotificationSettings;
        INSERT INTO notifications.ApplicationPushNotificationSettings (ApplicationName, PushNotificationSettingsJson) VALUES (N'TicketDesk', N'{{{DefaultJson}}}');
        INSERT INTO dbo.ApplicationSettings (ApplicationName) SELECT N'TicketDesk' WHERE NOT EXISTS (SELECT 1 FROM dbo.ApplicationSettings);
        UPDATE dbo.ApplicationSettings SET ClientSettingsJson = N'{"Settings":{}}' WHERE ApplicationName = N'TicketDesk';
        """;

    private WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program>? _seeded;
    private WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program>? _host;

    private WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program> Host => _host!;

    public async Task InitializeAsync()
    {
        _seeded = api.WithWebHostBuilder(builder => builder.UseSetting("TicketDesk:DemoModeEnabled", "true"));
        _ = _seeded.Server; // The start in demo mode seeds the demo data: the settings, the roles and the demo users.
        _host = api.WithWebHostBuilder(builder => builder.UseSetting("TicketDesk:DemoModeEnabled", "false"));
        _ = _host.Server;
        await SeedDatabase.ExecuteAsync(api, s_restoreSql);
    }

    public async Task DisposeAsync()
    {
        await SeedDatabase.ExecuteAsync(api, s_restoreSql);
        if (_host is not null)
        {
            await _host.DisposeAsync();
        }

        if (_seeded is not null)
        {
            await _seeded.DisposeAsync();
        }
    }

    [Fact]
    [Trait("Item", "P-023")]
    public async Task The_page_reads_the_stored_settings_the_site_root_and_the_providers()
    {
        await StoreAsync(StoredSmtpJson, "https://help.example.com");
        using var client = await SignedInClientAsync(Host, Admin);

        var page = await client.GetFromJsonAsync<NotificationSettingsDto>(Address);

        page!.DemoMode.ShouldBeFalse();
        page.Settings.ShouldBe(new NotificationSettingsForm
        {
            IsEnabled = true,
            IsBackgroundQueueEnabled = false,
            SiteRootUrl = "https://help.example.com",
            DeliveryIntervalMinutes = 5,
            RetryAttempts = 3,
            RetryIntervalMinutes = 4,
            IsBroadcastEnabled = false,
            BroadcastMode = 1,
            SendToCustomEmailAddress = "desk@example.com",
            SendToCustomEmailDisplayName = "Desk",
            ExcludeSubscriberEvents = false,
            IsConsolidationEnabled = false,
            InitialConsolidationDelayMinutes = 3,
            MaxConsolidationDelayMinutes = 12,
        });
        page.Providers.ShouldBe([
            new DeliveryProviderDto(SendGrid, "sendgrid", "SendGrid Provider (Email)", false),
            new DeliveryProviderDto(Smtp, "smtp", "SMTP Provider (Email)", true)]);
    }

    [Fact]
    [Trait("Item", "P-023")]
    public async Task Without_stored_settings_the_page_reads_the_defaults()
    {
        await SeedDatabase.ExecuteAsync(api, "DELETE FROM notifications.ApplicationPushNotificationSettings;");
        using var client = await SignedInClientAsync(Host, Admin);

        var page = await client.GetFromJsonAsync<NotificationSettingsDto>(Address);

        page!.Settings.ShouldBe(new NotificationSettingsForm
        {
            IsBackgroundQueueEnabled = true,
            SiteRootUrl = string.Empty,
            DeliveryIntervalMinutes = 2,
            RetryAttempts = 5,
            RetryIntervalMinutes = 2,
            IsBroadcastEnabled = true,
            ExcludeSubscriberEvents = true,
            IsConsolidationEnabled = true,
            InitialConsolidationDelayMinutes = 2,
            MaxConsolidationDelayMinutes = 10,
        });
        page.Providers.Select(provider => provider.IsEnabled).ShouldBe([false, false]);
    }

    [Fact]
    [Trait("Item", "P-023")]
    public async Task In_demo_mode_the_page_says_so()
    {
        using var client = await SignedInClientAsync(_seeded!, Admin);

        var page = await client.GetFromJsonAsync<NotificationSettingsDto>(Address);

        page!.DemoMode.ShouldBeTrue();
    }

    [Fact]
    [Trait("Item", "P-023")]
    public async Task A_save_stores_each_value_keeps_the_providers_and_trims_the_site_root()
    {
        await StoreAsync(StoredSmtpJson, "https://help.example.com");
        using var client = await SignedInClientAsync(Host, Admin);

        using var response = await client.PostAsJsonAsync(Address, new NotificationSettingsForm
        {
            IsEnabled = false,
            IsBackgroundQueueEnabled = true,
            SiteRootUrl = "https://desk.example.com//",
            DeliveryIntervalMinutes = 7,
            RetryAttempts = 1,
            RetryIntervalMinutes = 6,
            IsBroadcastEnabled = true,
            BroadcastMode = 0,
            SendToCustomEmailAddress = "other@example.com",
            SendToCustomEmailDisplayName = "Other",
            ExcludeSubscriberEvents = true,
            IsConsolidationEnabled = true,
            InitialConsolidationDelayMinutes = 1,
            MaxConsolidationDelayMinutes = 20,
        });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var page = await response.Content.ReadFromJsonAsync<NotificationSettingsDto>();
        page!.Settings.SiteRootUrl.ShouldBe("https://desk.example.com");
        page.Settings.DeliveryIntervalMinutes.ShouldBe(7);
        page.Providers.Single(provider => provider.Kind == "smtp").IsEnabled.ShouldBeTrue();
        (await SeedDatabase.LinesAsync(api, """
            SELECT CONCAT(JSON_VALUE(s, '$.IsEnabled'), '|', JSON_VALUE(s, '$.IsBackgroundQueueEnabled'), '|', JSON_VALUE(s, '$.DeliveryIntervalMinutes'),
                '|', JSON_VALUE(s, '$.RetryAttempts'), '|', JSON_VALUE(s, '$.RetryIntervalMinutes'),
                '|', JSON_VALUE(s, '$.BroadcastSettings.IsBroadcastEnabled'), '|', JSON_VALUE(s, '$.BroadcastSettings.BroadcastMode'),
                '|', JSON_VALUE(s, '$.BroadcastSettings.SendToCustomEmailAddress'), '|', JSON_VALUE(s, '$.BroadcastSettings.SendToCustomEmailDisplayName'),
                '|', JSON_VALUE(s, '$.AntiNoiseSettings.ExcludeSubscriberEvents'), '|', JSON_VALUE(s, '$.AntiNoiseSettings.IsConsolidationEnabled'),
                '|', JSON_VALUE(s, '$.AntiNoiseSettings.InitialConsolidationDelayMinutes'), '|', JSON_VALUE(s, '$.AntiNoiseSettings.MaxConsolidationDelayMinutes'),
                '|', JSON_VALUE(s, '$.DeliveryProviderSettings[0].ProviderConfigurationData.SmtpPassword'),
                '|', (SELECT JSON_VALUE(ClientSettingsJson, '$.Settings.DefaultSiteRootUrl') FROM dbo.ApplicationSettings WHERE ApplicationName = N'TicketDesk'))
            FROM (SELECT PushNotificationSettingsJson AS s FROM notifications.ApplicationPushNotificationSettings WHERE ApplicationName = N'TicketDesk') x;
            """)).ShouldBe(["false|true|7|1|6|true|0|other@example.com|Other|true|true|1|20|Sm7p-pass|https://desk.example.com"]);
    }

    [Fact]
    [Trait("Item", "P-023")]
    public async Task A_save_without_stored_settings_stores_them()
    {
        await SeedDatabase.ExecuteAsync(api, "DELETE FROM notifications.ApplicationPushNotificationSettings;");
        using var client = await SignedInClientAsync(Host, Admin);

        using var response = await client.PostAsJsonAsync(Address, Form() with { RetryAttempts = 8 });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await SeedDatabase.LinesAsync(api, "SELECT CONCAT(ApplicationName, '|', JSON_VALUE(PushNotificationSettingsJson, '$.RetryAttempts'), '|', JSON_QUERY(PushNotificationSettingsJson, '$.DeliveryProviderSettings')) FROM notifications.ApplicationPushNotificationSettings;"))
            .ShouldBe(["TicketDesk|8|[]"]);
    }

    [Theory]
    [Trait("Item", "P-023")]
    [InlineData("RetryAttempts", "The Number of Retry Attempts field is required.")]
    [InlineData("SendToCustomEmailAddress", "The To Email Address field is not a valid e-mail address.")]
    public async Task A_save_with_a_missing_number_or_a_wrong_address_is_refused(string field, string message)
    {
        using var client = await SignedInClientAsync(Host, Admin);
        var form = field == "RetryAttempts" ? Form() with { RetryAttempts = null, DeliveryIntervalMinutes = 9 } : Form() with { SendToCustomEmailAddress = "not an address", DeliveryIntervalMinutes = 9 };

        using var response = await client.PostAsJsonAsync(Address, form);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<ValidationProblemDetails>())!.Errors[field].ShouldBe([message]);
        (await SeedDatabase.LinesAsync(api, "SELECT JSON_VALUE(PushNotificationSettingsJson, '$.DeliveryIntervalMinutes') FROM notifications.ApplicationPushNotificationSettings;")).ShouldBe(["2"]);
    }

    [Fact]
    [Trait("Item", "P-023")]
    public async Task The_smtp_configuration_shows_its_fields_but_never_the_password()
    {
        await StoreAsync(StoredSmtpJson, string.Empty);
        using var client = await SignedInClientAsync(Host, Admin);

        var page = await client.GetFromJsonAsync<DeliveryProviderConfigurationDto>($"{Address}/providers/smtp");

        page!.ProviderAssemblyQualifiedName.ShouldBe(Smtp);
        page.Name.ShouldBe("SMTP Provider (Email)");
        page.IsEnabled.ShouldBeTrue();
        page.Fields.Select(field => $"{field.Name}|{field.Label}|{field.Type}|{field.Value}").ShouldBe([
            "SmtpServer|SMTP Server Name|text|mail.example.com",
            "SmtpPort|SMTP Port|number|587",
            "EnableSsl|Enable SSL|checkbox|true",
            "SmtpUserName|SMTP User Name|text|mailer",
            "SmtpPassword|SMTP Password|password|",
            "SmtpFromAddress|SMTP From Address|email|helpdesk@example.com",
            "SmtpFromDisplayName|SMTP From Display Name|text|TicketDesk"]);
        page.Fields[4].Description.ShouldBe("Leave empty if authentication is not required");
    }

    [Fact]
    [Trait("Item", "P-023")]
    public async Task A_provider_never_configured_shows_its_defaults()
    {
        using var client = await SignedInClientAsync(Host, Admin);

        var smtp = await client.GetFromJsonAsync<DeliveryProviderConfigurationDto>($"{Address}/providers/smtp");
        var sendGrid = await client.GetFromJsonAsync<DeliveryProviderConfigurationDto>($"{Address}/providers/sendgrid");

        smtp!.IsEnabled.ShouldBeFalse();
        smtp.Fields.Select(field => field.Value ?? "-").ShouldBe(["localhost", "25", "false", "-", "-", "-", "TicketDesk"]);
        sendGrid!.Name.ShouldBe("SendGrid Provider (Email)");
        sendGrid.Fields.Select(field => $"{field.Name}|{field.Type}|{field.Value ?? "-"}|{field.Prompt ?? "-"}").ShouldBe([
            "ApiKey|password|-|-",
            "FromAddress|email|-|-",
            "FromDisplayName|text|-|-",
            "EnableClickTracking|checkbox|false|Enabled",
            "EnableOpenTracking|checkbox|false|Enabled",
            "EnableGravatar|checkbox|false|Enabled",
            "SendToSink|checkbox|false|Enabled"]);
    }

    [Fact]
    [Trait("Item", "P-023")]
    public async Task Saving_the_smtp_configuration_stores_it_and_an_empty_password_keeps_the_stored_one()
    {
        await StoreAsync(StoredSmtpJson, string.Empty);
        using var client = await SignedInClientAsync(Host, Admin);

        using var response = await client.PostAsJsonAsync($"{Address}/providers/smtp", new DeliveryProviderForm
        {
            IsEnabled = false,
            Values = new()
            {
                ["SmtpServer"] = "relay.example.com",
                ["SmtpPort"] = "25",
                ["EnableSsl"] = "false",
                ["SmtpUserName"] = string.Empty,
                ["SmtpPassword"] = string.Empty,
                ["SmtpFromAddress"] = "desk@example.com",
                ["SmtpFromDisplayName"] = "Desk",
            },
        });

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await SeedDatabase.LinesAsync(api, "SELECT JSON_QUERY(PushNotificationSettingsJson, '$.DeliveryProviderSettings') FROM notifications.ApplicationPushNotificationSettings;")).ShouldBe([
            $$$"""[{"ProviderAssemblyQualifiedName":"{{{Smtp}}}","IsEnabled":false,"ProviderConfigurationData":{"SmtpServer":"relay.example.com","SmtpPort":25,"EnableSsl":false,"SmtpUserName":null,"SmtpPassword":"Sm7p-pass","SmtpFromAddress":"desk@example.com","SmtpFromDisplayName":"Desk"}}]"""]);
    }

    [Fact]
    [Trait("Item", "P-023")]
    public async Task Saving_a_provider_never_configured_adds_it_with_its_password()
    {
        using var client = await SignedInClientAsync(Host, Admin);

        using var response = await client.PostAsJsonAsync($"{Address}/providers/sendgrid", new DeliveryProviderForm
        {
            IsEnabled = true,
            Values = new()
            {
                ["ApiKey"] = "SG.key",
                ["FromAddress"] = "desk@example.com",
                ["FromDisplayName"] = "Desk",
                ["EnableClickTracking"] = "true",
                ["EnableOpenTracking"] = "false",
                ["EnableGravatar"] = "false",
                ["SendToSink"] = "true",
            },
        });

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await SeedDatabase.LinesAsync(api, "SELECT JSON_QUERY(PushNotificationSettingsJson, '$.DeliveryProviderSettings') FROM notifications.ApplicationPushNotificationSettings;")).ShouldBe([
            $$$"""[{"ProviderAssemblyQualifiedName":"{{{SendGrid}}}","IsEnabled":true,"ProviderConfigurationData":{"ApiKey":"SG.key","FromAddress":"desk@example.com","FromDisplayName":"Desk","EnableClickTracking":true,"EnableOpenTracking":false,"EnableGravatar":false,"SendToSink":true}}]"""]);
    }

    [Fact]
    [Trait("Item", "P-023")]
    public async Task Required_provider_fields_left_empty_are_refused_with_their_messages()
    {
        using var client = await SignedInClientAsync(Host, Admin);

        using var response = await client.PostAsJsonAsync($"{Address}/providers/smtp", new DeliveryProviderForm
        {
            IsEnabled = true,
            Values = new() { ["SmtpServer"] = string.Empty, ["SmtpPort"] = "25", ["EnableSsl"] = "false", ["SmtpFromAddress"] = null, ["SmtpFromDisplayName"] = "Desk" },
        });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var errors = (await response.Content.ReadFromJsonAsync<ValidationProblemDetails>())!.Errors;
        errors["SmtpServer"].ShouldBe(["The SMTP Server Name field is required."]);
        errors["SmtpFromAddress"].ShouldBe(["The SMTP From Address field is required."]);
        (await SeedDatabase.LinesAsync(api, "SELECT JSON_QUERY(PushNotificationSettingsJson, '$.DeliveryProviderSettings') FROM notifications.ApplicationPushNotificationSettings;")).ShouldBe(["[]"]);
    }

    [Theory]
    [Trait("Item", "P-023")]
    [InlineData("GET", "/providers/fax")]
    [InlineData("POST", "/providers/fax")]
    public async Task An_unknown_provider_is_not_found(string method, string path)
    {
        using var client = await SignedInClientAsync(Host, Admin);
        using var request = new HttpRequestMessage(new HttpMethod(method), Address + path);
        request.Content = method == "POST" ? JsonContent.Create(new DeliveryProviderForm()) : null;

        using var response = await client.SendAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Theory]
    [Trait("Item", "P-023")]
    [InlineData("staff@example.com", "GET", "")]
    [InlineData("staff@example.com", "POST", "")]
    [InlineData("staff@example.com", "GET", "/providers/smtp")]
    [InlineData("staff@example.com", "POST", "/providers/smtp")]
    [InlineData("user@example.com", "GET", "")]
    [InlineData("user@example.com", "POST", "")]
    [InlineData("user@example.com", "GET", "/providers/smtp")]
    [InlineData("user@example.com", "POST", "/providers/smtp")]
    public async Task A_user_who_is_no_administrator_is_refused(string userName, string method, string path)
    {
        using var client = await SignedInClientAsync(Host, userName);
        using var request = new HttpRequestMessage(new HttpMethod(method), Address + path);
        request.Content = method != "POST" ? null : path.Length == 0
            ? JsonContent.Create(Form() with { IsEnabled = true })
            : JsonContent.Create(new DeliveryProviderForm { IsEnabled = true, Values = new() { ["SmtpServer"] = "x", ["SmtpFromAddress"] = "a@example.com", ["SmtpFromDisplayName"] = "x" } });

        using var response = await client.SendAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await SeedDatabase.LinesAsync(api, "SELECT PushNotificationSettingsJson FROM notifications.ApplicationPushNotificationSettings;")).ShouldBe([DefaultJson]);
    }

    /// <summary>Each field of each provider with its label, its prompt and its help, from the push notification resources (written after the code, T-2).</summary>
    [Theory]
    [Trait("Item", "P-023")]
    [InlineData("sendgrid", new[]
    {
        "ApiKey|ApiKey|-|The ApiKey used to authenticate with SendGrid (this provider does not support username/password credentials).",
        "FromAddress|From Address|-|The email address to use when sending email from this povider",
        "FromDisplayName|From Display Name|-|The friendly name to use in the from address",
        "EnableClickTracking|Click Tracking|Enabled|Enables SendGrid's click tracking feature",
        "EnableOpenTracking|Open Tracking|Enabled|Enables SendGrid's open tracking feature",
        "EnableGravatar|Gravatar|Enabled|Enables SendGrid's gravatar feature (you should make sure the from account configured here has a gravatar account)",
        "SendToSink|Send to Sink|Enabled|Sends all emails to SendGrid's sink address (useful when testing email delivery to prevent sending mail to real recipients)",
    })]
    [InlineData("smtp", new[]
    {
        "SmtpServer|SMTP Server Name|-|-",
        "SmtpPort|SMTP Port|-|-",
        "EnableSsl|Enable SSL|-|-",
        "SmtpUserName|SMTP User Name|-|Leave empty if authentication is not required",
        "SmtpPassword|SMTP Password|-|Leave empty if authentication is not required",
        "SmtpFromAddress|SMTP From Address|-|The email address to use when sending email from this povider",
        "SmtpFromDisplayName|SMTP From Display Name|-|The friendly name to use in the from address",
    })]
    public async Task Each_provider_field_shows_its_label_prompt_and_help(string kind, string[] expected)
    {
        using var client = await SignedInClientAsync(Host, Admin);

        var page = await client.GetFromJsonAsync<DeliveryProviderConfigurationDto>($"{Address}/providers/{kind}");

        page!.Fields.Select(field => $"{field.Name}|{field.Label}|{field.Prompt ?? "-"}|{field.Description ?? "-"}").ShouldBe(expected);
    }

    /// <summary>Every required field of each provider left empty is refused with its message; the others are not (written after the code, T-2).</summary>
    [Theory]
    [Trait("Item", "P-023")]
    [InlineData("sendgrid", new[] { "ApiKey: The ApiKey field is required.", "FromAddress: The From Address field is required.", "FromDisplayName: The From Display Name field is required." })]
    [InlineData("smtp", new[] { "SmtpFromAddress: The SMTP From Address field is required.", "SmtpFromDisplayName: The SMTP From Display Name field is required.", "SmtpServer: The SMTP Server Name field is required." })]
    public async Task Every_required_provider_field_left_empty_is_refused(string kind, string[] expected)
    {
        using var client = await SignedInClientAsync(Host, Admin);

        using var response = await client.PostAsJsonAsync($"{Address}/providers/{kind}", new DeliveryProviderForm { IsEnabled = true });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<ValidationProblemDetails>())!.Errors
            .SelectMany(field => field.Value.Select(message => $"{field.Key}: {message}")).Order(StringComparer.Ordinal).ShouldBe(expected);
    }

    /// <summary>A port that is no number is refused with the model binding's message of the original (written after the code, T-2).</summary>
    [Fact]
    [Trait("Item", "P-023")]
    public async Task A_port_that_is_no_number_is_refused()
    {
        using var client = await SignedInClientAsync(Host, Admin);

        using var response = await client.PostAsJsonAsync($"{Address}/providers/smtp", new DeliveryProviderForm
        {
            Values = new() { ["SmtpServer"] = "mail.example.com", ["SmtpPort"] = "abc", ["SmtpFromAddress"] = "desk@example.com", ["SmtpFromDisplayName"] = "Desk" },
        });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<ValidationProblemDetails>())!.Errors["SmtpPort"].ShouldBe(["The value 'abc' is not valid for SMTP Port."]);
    }

    /// <summary>A provider saved while no settings are stored stores them with it (written after the code, T-2).</summary>
    [Fact]
    [Trait("Item", "P-023")]
    public async Task Saving_a_provider_without_stored_settings_stores_them()
    {
        await SeedDatabase.ExecuteAsync(api, "DELETE FROM notifications.ApplicationPushNotificationSettings;");
        using var client = await SignedInClientAsync(Host, Admin);

        using var response = await client.PostAsJsonAsync($"{Address}/providers/smtp", new DeliveryProviderForm
        {
            IsEnabled = true,
            Values = new() { ["SmtpServer"] = "mail.example.com", ["SmtpFromAddress"] = "desk@example.com", ["SmtpFromDisplayName"] = "Desk" },
        });

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await SeedDatabase.LinesAsync(api, "SELECT CONCAT(JSON_VALUE(PushNotificationSettingsJson, '$.RetryAttempts'), '|', JSON_VALUE(PushNotificationSettingsJson, '$.DeliveryProviderSettings[0].ProviderConfigurationData.SmtpServer')) FROM notifications.ApplicationPushNotificationSettings;"))
            .ShouldBe(["5|mail.example.com"]);
    }

    /// <summary>
    /// Without application settings the page reads no site root URL, and a save stores them with it (written after the code, T-2).
    /// </summary>
    [Fact]
    [Trait("Item", "P-023")]
    public async Task A_save_without_application_settings_stores_them_with_the_site_root()
    {
        await SeedDatabase.ExecuteAsync(api, "DELETE FROM dbo.ApplicationSettings;");
        using var client = await SignedInClientAsync(Host, Admin);

        (await client.GetFromJsonAsync<NotificationSettingsDto>(Address))!.Settings.SiteRootUrl.ShouldBe(string.Empty);
        using var response = await client.PostAsJsonAsync(Address, Form() with { SiteRootUrl = "https://desk.example.com/" });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await SeedDatabase.LinesAsync(api, "SELECT JSON_VALUE(ClientSettingsJson, '$.Settings.DefaultSiteRootUrl') FROM dbo.ApplicationSettings;")).ShouldBe(["https://desk.example.com"]);
    }

    /// <summary>
    /// A save tells the background notification work to read the settings again, as the original's restart makes it; the custom address and
    /// display name left empty are stored as null (written after the code, T-2).
    /// </summary>
    [Fact]
    [Trait("Item", "P-023")]
    public async Task A_save_stores_empty_texts_as_null_and_has_the_background_work_read_the_settings_again()
    {
        using var client = await SignedInClientAsync(Host, Admin);
        var changed = Host.Services.GetRequiredService<NotificationSettingsSignal>().Changed;

        using var response = await client.PostAsJsonAsync(Address, Form() with { SendToCustomEmailAddress = string.Empty, SendToCustomEmailDisplayName = string.Empty });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        changed.IsCancellationRequested.ShouldBeTrue();
        (await SeedDatabase.LinesAsync(api, "SELECT JSON_QUERY(PushNotificationSettingsJson, '$.BroadcastSettings') FROM notifications.ApplicationPushNotificationSettings;"))
            .ShouldBe(["""{"BroadcastMode":0,"IsBroadcastEnabled":true,"SendToCustomEmailAddress":null,"SendToCustomEmailDisplayName":null}"""]);
    }

    /// <summary>An unknown provider's answer names it (written after the code, T-2).</summary>
    [Theory]
    [Trait("Item", "P-023")]
    [InlineData("GET")]
    [InlineData("POST")]
    public async Task An_unknown_provider_is_named_in_the_answer(string method)
    {
        using var client = await SignedInClientAsync(Host, Admin);
        using var request = new HttpRequestMessage(new HttpMethod(method), $"{Address}/providers/fax");
        request.Content = method == "POST" ? JsonContent.Create(new DeliveryProviderForm()) : null;

        using var response = await client.SendAsync(request);

        (await response.Content.ReadFromJsonAsync<ProblemDetails>())!.Title.ShouldBe("No such delivery provider.");
    }

    private static NotificationSettingsForm Form() => new()
    {
        IsBackgroundQueueEnabled = true,
        SiteRootUrl = string.Empty,
        DeliveryIntervalMinutes = 2,
        RetryAttempts = 5,
        RetryIntervalMinutes = 2,
        IsBroadcastEnabled = true,
        ExcludeSubscriberEvents = true,
        IsConsolidationEnabled = true,
        InitialConsolidationDelayMinutes = 2,
        MaxConsolidationDelayMinutes = 10,
    };

    private Task StoreAsync(string settingsJson, string siteRoot) => SeedDatabase.ExecuteAsync(api, $$$"""
        UPDATE notifications.ApplicationPushNotificationSettings SET PushNotificationSettingsJson = N'{{{settingsJson}}}';
        UPDATE dbo.ApplicationSettings SET ClientSettingsJson = N'{"Settings":{"DefaultSiteRootUrl":"{{{siteRoot}}}"}}';
        """);

    private static async Task<HttpClient> SignedInClientAsync(WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program> factory, string userName)
    {
        using var anonymous = factory.CreateClient();
        using var signIn = await anonymous.PostAsJsonAsync("/api/auth/sign-in", new SignIn { UserNameOrEmail = userName, Password = "123456" });
        signIn.EnsureSuccessStatusCode();
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", (await signIn.Content.ReadFromJsonAsync<SessionDto>())!.Token);
        return client;
    }
}
