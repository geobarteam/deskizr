using System.Text.Json.Nodes;
using Deskizr.Application.Tickets.Domain;
using Shouldly;

namespace Deskizr.Test.Unit.Tickets;

/// <summary>
/// Roadmap item P-023: the push notification settings page's rules on the stored JSON, each with its expected value from the original's
/// code: a part the JSON leaves out reads as the default of a new <c>ApplicationPushNotificationSetting</c> (<c>ApplicationPushNotificationSetting.cs:29-41,
/// 110-197</c>); a number that is none is refused by the model binding; the site root URL's last slashes are cut
/// (<c>PushNotificationSettingsController.cs:63</c>). Written after the code, for the mutation check (T-2).
/// </summary>
public sealed class NotificationSettingsRulesTests
{
    [Theory]
    [Trait("Item", "P-023")]
    [InlineData("{}")]
    [InlineData("""{"AntiNoiseSettings":{},"BroadcastSettings":{}}""")]
    public void Settings_that_leave_every_part_out_read_as_the_defaults(string json) =>
        NotificationSettingsRules.Values(json).ShouldBe(new NotificationSettingsValues(false, true, 2, 5, 2, true, 0, null, null, true, true, 2, 10));

    [Fact]
    [Trait("Item", "P-023")]
    public void Settings_without_a_provider_list_have_both_providers_off()
    {
        var providers = NotificationSettingsRules.Providers("{}");

        providers.Select(provider => $"{provider.Type.Key} {provider.IsEnabled} {provider.Configuration is null}").ShouldBe(["sendgrid False True", "smtp False True"]);
    }

    [Fact]
    [Trait("Item", "P-023")]
    public void A_port_that_is_no_number_is_named_and_left_out_of_the_configuration()
    {
        var (configuration, missing, notNumbers) = NotificationSettingsRules.Configure(
            DeliveryProviderTypes.Smtp, null, new Dictionary<string, string?> { ["SmtpServer"] = "mail", ["SmtpPort"] = "abc", ["SmtpFromAddress"] = "a@example.com", ["SmtpFromDisplayName"] = "A" });

        configuration["SmtpPort"].ShouldBeNull();
        missing.ShouldBeEmpty();
        notNumbers.Select(entry => $"{entry.Field.Name} {entry.Value}").ShouldBe(["SmtpPort abc"]);
    }

    [Fact]
    [Trait("Item", "P-023")]
    public void A_provider_saved_into_settings_without_a_provider_list_starts_one()
    {
        var json = NotificationSettingsRules.WithProvider("""{"IsEnabled":true}""", DeliveryProviderTypes.Smtp, true, new JsonObject { ["SmtpServer"] = "mail" });

        json.ShouldBe("""{"IsEnabled":true,"DeliveryProviderSettings":[{"ProviderAssemblyQualifiedName":"TicketDesk.PushNotifications.Delivery.SmtpDeliveryProvider, TicketDesk.PushNotifications, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null","IsEnabled":true,"ProviderConfigurationData":{"SmtpServer":"mail"}}]}""");
    }

    [Fact]
    [Trait("Item", "P-023")]
    public void A_provider_saved_keeps_the_other_providers_stored()
    {
        const string Stored = """{"DeliveryProviderSettings":[{"ProviderAssemblyQualifiedName":"TicketDesk.PushNotifications.Delivery.SendGridDeliveryProvider, TicketDesk.PushNotifications","IsEnabled":true,"ProviderConfigurationData":{"ApiKey":"k"}}]}""";

        var json = NotificationSettingsRules.WithProvider(Stored, DeliveryProviderTypes.Smtp, false, new JsonObject { ["SmtpServer"] = "mail" });

        NotificationSettingsRules.Providers(json).Select(provider => $"{provider.Type.Key} {provider.IsEnabled} {provider.Configuration?.ToJsonString()}")
            .ShouldBe(["sendgrid True {\"ApiKey\":\"k\"}", "smtp False {\"SmtpServer\":\"mail\"}"]);
    }

    [Theory]
    [Trait("Item", "P-023")]
    [InlineData(null, "https://help.example.com//", """{"Settings":{"DefaultSiteRootUrl":"https://help.example.com"}}""")]
    [InlineData("""{"Settings":{"DefaultTextEditorType":"pagedown"}}""", null, """{"Settings":{"DefaultTextEditorType":"pagedown","DefaultSiteRootUrl":""}}""")]
    public void The_site_root_url_is_saved_without_its_last_slashes_beside_the_other_client_settings(string? clientSettings, string? siteRootUrl, string expected)
    {
        var settings = new ApplicationSetting { ApplicationName = ApplicationSetting.TicketDesk, ClientSettingsJson = clientSettings };

        settings.ChangeSiteRootUrl(siteRootUrl);

        settings.ClientSettingsJson.ShouldBe(expected);
    }
}
