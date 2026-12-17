using System.Net;
using System.Text;
using Bunit;
using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client;
using Deskizr.Host.TicketDesk.Client.Tickets;
using Deskizr.Host.TicketDesk.Client.Tickets.Pages;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Http;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Refit;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// P-023: the push notification settings pages rendered with bUnit on the client's real registrations (BR-13), only the API client faked:
/// the in-process twin of <c>NotificationSettingsParityTests</c> for what the pages do (<c>Views/PushNotificationSettings/</c>).
/// </summary>
public sealed class TicketDeskPushNotificationSettingsPageTests : BunitContext
{
    private const string Smtp = "TicketDesk.PushNotifications.Delivery.SmtpDeliveryProvider, TicketDesk.PushNotifications, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null";

    private readonly INotificationSettingsApi _api = Substitute.For<INotificationSettingsApi>();

    public TicketDeskPushNotificationSettingsPageTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        Services.AddFakeAuthApi();
        Services.RemoveAll<INotificationSettingsApi>();
        Services.AddSingleton(_api);
        JSInterop.Mode = JSRuntimeMode.Loose;
        _api.GetAsync(Arg.Any<CancellationToken>()).Returns(Page(Stored()));
    }

    [Fact]
    [Trait("Item", "P-023")]
    public void The_page_shows_the_stored_settings_and_the_providers()
    {
        var cut = Render<NotificationSettingsPage>();

        cut.WaitForAssertion(() => cut.Find("#DeliveryIntervalMinutes").GetAttribute("value").ShouldBe("5"));
        cut.FindAll("main h2.panel-title").Select(title => title.TextContent).ShouldBe(["Delivery providers", "General settings", "New Ticket Notifications", "Anti-noise settings"]);
        cut.Find("#SmtpDeliveryProvider_IsEnabled").HasAttribute("checked").ShouldBeTrue();
        cut.Find("#SmtpDeliveryProvider_IsEnabled").HasAttribute("disabled").ShouldBeTrue();
        cut.Find("#SendGridDeliveryProvider_IsEnabled").HasAttribute("checked").ShouldBeFalse();
        cut.FindAll("main a.btn-link").Select(link => link.GetAttribute("href")).ShouldBe([
            "/admin/push-notification-settings/configure-provider?providerAssemblyQualifiedName=TicketDesk.PushNotifications.Delivery.SendGridDeliveryProvider%2C%20TicketDesk.PushNotifications%2C%20Version%3D1.0.0.0%2C%20Culture%3Dneutral%2C%20PublicKeyToken%3Dnull",
            "/admin/push-notification-settings/configure-provider?providerAssemblyQualifiedName=TicketDesk.PushNotifications.Delivery.SmtpDeliveryProvider%2C%20TicketDesk.PushNotifications%2C%20Version%3D1.0.0.0%2C%20Culture%3Dneutral%2C%20PublicKeyToken%3Dnull"]);
        cut.Find("#IsEnabled").HasAttribute("checked").ShouldBeTrue();
        cut.Find("#IsBackgroundQueueEnabled").HasAttribute("checked").ShouldBeFalse();
        cut.Find("#siteRootUrl").GetAttribute("value").ShouldBe("https://help.example.com");
        cut.Find("#RetryAttempts").GetAttribute("value").ShouldBe("3");
        cut.Find("#RetryIntervalMinutes").GetAttribute("value").ShouldBe("4");
        cut.Find("#BroadcastSettings_IsBroadcastEnabled").HasAttribute("checked").ShouldBeFalse();
        cut.Find("#BroadcastSettings_BroadcastMode").GetAttribute("value").ShouldBe("1");
        cut.Find("#BroadcastSettings_SendToCustomEmailAddress").GetAttribute("value").ShouldBe("desk@example.com");
        cut.Find("#BroadcastSettings_SendToCustomEmailDisplayName").GetAttribute("value").ShouldBe("Desk");
        cut.Find("#AntiNoiseSettings_ExcludeSubscriberEvents").HasAttribute("checked").ShouldBeFalse();
        cut.Find("#AntiNoiseSettings_IsConsolidationEnabled").HasAttribute("checked").ShouldBeTrue();
        cut.Find("#AntiNoiseSettings_InitialConsolidationDelayMinutes").GetAttribute("value").ShouldBe("3");
        cut.Find("#AntiNoiseSettings_MaxConsolidationDelayMinutes").GetAttribute("value").ShouldBe("12");
        cut.FindAll("main .alert").ShouldBeEmpty();
    }

    [Fact]
    [Trait("Item", "P-023")]
    public void Without_a_stored_site_root_the_current_one_is_offered_and_the_button_puts_it_back()
    {
        _api.GetAsync(Arg.Any<CancellationToken>()).Returns(Page(Stored() with { SiteRootUrl = string.Empty }));
        var cut = Render<NotificationSettingsPage>();
        cut.WaitForAssertion(() => cut.Find("#siteRootUrl").GetAttribute("value").ShouldBe("http://localhost"));

        cut.Find("#siteRootUrl").Change("https://other.example.com");
        cut.Find("#useCurrentUrlButton").Click();

        cut.Find("#siteRootUrl").GetAttribute("value").ShouldBe("http://localhost");
    }

    [Fact]
    [Trait("Item", "P-023")]
    public async Task A_save_sends_the_form_and_shows_it_saved_with_the_missing_provider_warning()
    {
        var saved = Stored() with { DeliveryIntervalMinutes = 9 };
        _api.UpdateAsync(Arg.Any<NotificationSettingsForm>(), Arg.Any<CancellationToken>()).Returns(new NotificationSettingsDto(false, saved, [Provider("sendgrid", false), Provider("smtp", false)]));
        var cut = Render<NotificationSettingsPage>();
        cut.WaitForAssertion(() => cut.Find("#DeliveryIntervalMinutes").GetAttribute("value").ShouldBe("5"));

        cut.Find("#DeliveryIntervalMinutes").Change("9");
        cut.Find("#BroadcastSettings_BroadcastMode").Change("0");
        cut.Find("form").Submit();

        cut.WaitForAssertion(() => cut.Find("main .alert-success").TextContent.ShouldContain("Settings saved!"));
        cut.Find("main .alert-danger").TextContent.ShouldBe("At least one provider must be enabled in order for messages to be sent.");
        await _api.Received(1).UpdateAsync(Arg.Is<NotificationSettingsForm>(form => form.DeliveryIntervalMinutes == 9 && form.BroadcastMode == 0 && form.IsEnabled), Arg.Any<CancellationToken>());
        cut.Find("#DeliveryIntervalMinutes").GetAttribute("value").ShouldBe("9");
    }

    [Fact]
    [Trait("Item", "P-023")]
    public async Task A_number_left_empty_shows_its_message_and_sends_nothing()
    {
        var cut = Render<NotificationSettingsPage>();
        cut.WaitForAssertion(() => cut.Find("#RetryAttempts").GetAttribute("value").ShouldBe("3"));

        cut.Find("#RetryAttempts").Change(string.Empty);
        cut.Find("form").Submit();

        cut.FindAll("main .field-validation-error").Select(message => message.TextContent).ShouldBe(["The Number of Retry Attempts field is required."]);
        await _api.DidNotReceive().UpdateAsync(Arg.Any<NotificationSettingsForm>(), Arg.Any<CancellationToken>());
    }

    /// <summary>A custom address emptied is none, no wrong address: the form is sent (written after the code, with the fault it found, T-2).</summary>
    [Fact]
    [Trait("Item", "P-023")]
    public async Task A_custom_address_emptied_is_sent_as_none()
    {
        _api.UpdateAsync(Arg.Any<NotificationSettingsForm>(), Arg.Any<CancellationToken>()).Returns(Page(Stored()));
        var cut = Render<NotificationSettingsPage>();
        cut.WaitForAssertion(() => cut.Find("#BroadcastSettings_SendToCustomEmailAddress").GetAttribute("value").ShouldBe("desk@example.com"));

        cut.Find("#BroadcastSettings_SendToCustomEmailAddress").Change(string.Empty);
        cut.Find("form").Submit();

        await _api.Received(1).UpdateAsync(Arg.Is<NotificationSettingsForm>(form => form.SendToCustomEmailAddress == null), Arg.Any<CancellationToken>());
    }

    [Theory]
    [Trait("Item", "P-023")]
    [InlineData("help desk", false)]
    [InlineData("ftp://help.example.com", false)]
    [InlineData("http://127.0.0.1:80", true)]
    [InlineData("https://help.example.com/desk", true)]
    public async Task A_site_root_that_is_no_url_shows_its_message_and_sends_nothing(string siteRoot, bool sent)
    {
        _api.UpdateAsync(Arg.Any<NotificationSettingsForm>(), Arg.Any<CancellationToken>()).Returns(Page(Stored()));
        var cut = Render<NotificationSettingsPage>();
        cut.WaitForAssertion(() => cut.Find("#siteRootUrl").GetAttribute("value").ShouldBe("https://help.example.com"));

        cut.Find("#siteRootUrl").Change(siteRoot);
        cut.Find("form").Submit();

        cut.FindAll("main .field-validation-error").Select(message => message.TextContent).ShouldBe(sent
            ? []
            : ["The url is invalid. If you are trying to use localhost for testing, specify the loopback IP address instead (http://127.0.0.1:80)"]);
        await _api.Received(sent ? 1 : 0).UpdateAsync(Arg.Any<NotificationSettingsForm>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    [Trait("Item", "P-023")]
    public void In_demo_mode_the_page_shows_only_its_alert()
    {
        _api.GetAsync(Arg.Any<CancellationToken>()).Returns(new NotificationSettingsDto(true, Stored(), []));

        var cut = Render<NotificationSettingsPage>();

        cut.WaitForAssertion(() => cut.Find("main .alert-warning").TextContent.ShouldContain("TicketDesk is running demo mode. Push notifications are disabled."));
        cut.FindAll("form").ShouldBeEmpty();
    }

    [Fact]
    [Trait("Item", "P-023")]
    public void Settings_the_api_cannot_give_fail_the_page()
    {
        _api.GetAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException("down"));

        Should.Throw<InvalidOperationException>(() => Render<NotificationSettingsPage>());
    }

    [Fact]
    [Trait("Item", "P-023")]
    public async Task The_provider_page_shows_its_fields_and_a_save_goes_back_to_the_settings()
    {
        _api.GetProviderAsync("smtp", Arg.Any<CancellationToken>()).Returns(Configuration());
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo($"/admin/push-notification-settings/configure-provider?providerAssemblyQualifiedName={Uri.EscapeDataString(Smtp)}");
        var cut = Render<ConfigureDeliveryProviderPage>();
        cut.WaitForAssertion(() => cut.Find("#SmtpServer").GetAttribute("value").ShouldBe("mail.example.com"));
        cut.Find("main h2.panel-title").TextContent.Trim().ShouldBe("SMTP Provider (Email)");
        cut.FindAll("main label.control-label").Select(label => label.TextContent.Trim()).ShouldBe(["Provider", "SMTP Server Name", "SMTP Port", "SMTP Password"]);
        cut.Find("#IsEnabled").HasAttribute("checked").ShouldBeTrue();
        cut.Find("#SmtpPort").GetAttribute("type").ShouldBe("number");
        cut.Find("#SmtpPassword").GetAttribute("type").ShouldBe("password");
        cut.Find("#SmtpPassword").GetAttribute("value").ShouldBeNullOrEmpty();
        cut.Find("main .help-block").TextContent.ShouldBe("Leave empty if authentication is not required");

        cut.Find("#SmtpServer").Change("relay.example.com");
        cut.Find("#IsEnabled").Change(false);
        cut.Find("form").Submit();

        cut.WaitForAssertion(() => navigation.Uri.ShouldBe("http://localhost/admin/push-notification-settings"));
        await _api.Received(1).UpdateProviderAsync(
            "smtp",
            Arg.Is<DeliveryProviderForm>(form => !form.IsEnabled && form.Values["SmtpServer"] == "relay.example.com" && form.Values["SmtpPort"] == "587" && form.Values["SmtpPassword"] == null),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    [Trait("Item", "P-023")]
    public async Task A_refused_provider_save_shows_each_message_at_its_field()
    {
        _api.GetProviderAsync("smtp", Arg.Any<CancellationToken>()).Returns(Configuration());
        var problem = """{"title":"One or more validation errors occurred.","status":400,"errors":{"SmtpServer":["The SMTP Server Name field is required."]}}""";
        _api.UpdateProviderAsync("smtp", Arg.Any<DeliveryProviderForm>(), Arg.Any<CancellationToken>()).ThrowsAsync(await ApiException.Create(
            new HttpRequestMessage(HttpMethod.Post, "https://localhost:7028/api/admin/push-notification-settings/providers/smtp"),
            HttpMethod.Post,
            new HttpResponseMessage(HttpStatusCode.BadRequest) { Content = new StringContent(problem, Encoding.UTF8, "application/problem+json") },
            RefitSettings.ForJsonContext(ApiJsonContext.Default)));
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo($"/admin/push-notification-settings/configure-provider?providerAssemblyQualifiedName={Uri.EscapeDataString(Smtp)}");
        var cut = Render<ConfigureDeliveryProviderPage>();
        cut.WaitForAssertion(() => cut.Find("#SmtpServer").GetAttribute("value").ShouldBe("mail.example.com"));

        cut.Find("#SmtpServer").Change(string.Empty);
        cut.Find("form").Submit();

        cut.WaitForAssertion(() => cut.FindAll("main .field-validation-error").Select(message => message.TextContent).ShouldBe(["The SMTP Server Name field is required."]));
        navigation.Uri.ShouldStartWith("http://localhost/admin/push-notification-settings/configure-provider");
    }

    [Fact]
    [Trait("Item", "P-023")]
    public void An_unknown_provider_type_fails_the_page()
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo("/admin/push-notification-settings/configure-provider?providerAssemblyQualifiedName=Fax");

        Should.Throw<InvalidOperationException>(() => Render<ConfigureDeliveryProviderPage>());
    }

    /// <summary>The SendGrid link opens SendGrid's form: a checkbox shows its value with its prompt, and is sent as it is ticked (written after the code, T-2).</summary>
    [Fact]
    [Trait("Item", "P-023")]
    public async Task The_sendgrid_page_shows_and_sends_its_checkboxes()
    {
        _api.GetProviderAsync("sendgrid", Arg.Any<CancellationToken>()).Returns(new DeliveryProviderConfigurationDto(SendGrid, "SendGrid Provider (Email)", false, [
            new("EnableClickTracking", "Click Tracking", "checkbox", "true", "Enabled", null),
            new("SendToSink", "Send to Sink", "checkbox", "false", "Enabled", null)]));
        Services.GetRequiredService<NavigationManager>().NavigateTo($"/admin/push-notification-settings/configure-provider?providerAssemblyQualifiedName={Uri.EscapeDataString(SendGrid)}");
        var cut = Render<ConfigureDeliveryProviderPage>();
        cut.WaitForAssertion(() => cut.Find("#EnableClickTracking").HasAttribute("checked").ShouldBeTrue());
        cut.Find("#SendToSink").HasAttribute("checked").ShouldBeFalse();
        cut.Find("#SendToSink").ParentElement!.TextContent.Trim().ShouldBe("Enabled");

        cut.Find("#EnableClickTracking").Change(false);
        cut.Find("#SendToSink").Change(true);
        cut.Find("form").Submit();

        await _api.Received(1).UpdateProviderAsync(
            "sendgrid",
            Arg.Is<DeliveryProviderForm>(form => form.Values.Count == 2 && form.Values["EnableClickTracking"] == "false" && form.Values["SendToSink"] == "true"),
            Arg.Any<CancellationToken>());
    }

    /// <summary>A second provider opened in the same session sends only its own fields (written after the code, T-2).</summary>
    [Fact]
    [Trait("Item", "P-023")]
    public async Task A_second_provider_opened_sends_only_its_own_fields()
    {
        _api.GetProviderAsync("smtp", Arg.Any<CancellationToken>()).Returns(Configuration());
        _api.GetProviderAsync("sendgrid", Arg.Any<CancellationToken>()).Returns(new DeliveryProviderConfigurationDto(SendGrid, "SendGrid Provider (Email)", false, [
            new("ApiKey", "ApiKey", "password", null, null, null)]));
        var model = Services.GetRequiredService<IConfigureDeliveryProviderViewModel>();

        await model.LoadAsync(Smtp);
        await model.LoadAsync(SendGrid);
        await model.SubmitAsync();

        await _api.Received(1).UpdateProviderAsync("sendgrid", Arg.Is<DeliveryProviderForm>(form => form.Values.Count == 1 && form.Values.ContainsKey("ApiKey")), Arg.Any<CancellationToken>());
    }

    /// <summary>An unknown provider type is named in the failure (written after the code, T-2).</summary>
    [Fact]
    [Trait("Item", "P-023")]
    public async Task An_unknown_provider_type_is_named_in_the_failure()
    {
        var model = Services.GetRequiredService<IConfigureDeliveryProviderViewModel>();

        (await Should.ThrowAsync<InvalidOperationException>(() => model.LoadAsync("Fax, Fax"))).Message.ShouldBe("No such delivery provider.");
    }

    private static string SendGrid => Smtp.Replace("Smtp", "SendGrid", StringComparison.Ordinal);

    private static NotificationSettingsDto Page(NotificationSettingsForm settings) =>
        new(false, settings, [Provider("sendgrid", false), Provider("smtp", true)]);

    private static DeliveryProviderDto Provider(string kind, bool enabled) => kind == "smtp"
        ? new(Smtp, "smtp", "SMTP Provider (Email)", enabled)
        : new(Smtp.Replace("Smtp", "SendGrid", StringComparison.Ordinal), "sendgrid", "SendGrid Provider (Email)", enabled);

    private static DeliveryProviderConfigurationDto Configuration() => new(Smtp, "SMTP Provider (Email)", true, [
        new("SmtpServer", "SMTP Server Name", "text", "mail.example.com", null, null),
        new("SmtpPort", "SMTP Port", "number", "587", null, null),
        new("SmtpPassword", "SMTP Password", "password", null, null, "Leave empty if authentication is not required")]);

    private static NotificationSettingsForm Stored() => new()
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
        IsConsolidationEnabled = true,
        InitialConsolidationDelayMinutes = 3,
        MaxConsolidationDelayMinutes = 12,
    };
}

/// <summary>
/// P-023 on the client's real registrations with its real Refit client, only the network faked: each call goes to its route on the
/// configured address, and its answer is read back.
/// </summary>
public sealed class TicketDeskPushNotificationSettingsClientTests : BunitContext
{
    private readonly List<(HttpMethod Method, Uri? Uri, string? Body)> _requested = [];

    public TicketDeskPushNotificationSettingsClientTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.ConfigureAll<HttpClientFactoryOptions>(options => options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = new RecordingHandler(_requested)));
    }

    [Fact]
    [Trait("Item", "P-023")]
    public async Task Each_call_goes_to_its_route_and_its_answer_is_read()
    {
        var settings = Services.GetRequiredService<INotificationSettingsServiceDelegate>();

        var page = await settings.GetAsync(CancellationToken.None);
        page.Error.ShouldBeNull();
        page.Value!.Settings.RetryAttempts.ShouldBe(4);
        page.Value.Providers.ShouldBe([new DeliveryProviderDto("Smtp, A", "smtp", "SMTP Provider (Email)", true)]);
        (await settings.UpdateAsync(new NotificationSettingsForm { RetryAttempts = 1 }, CancellationToken.None)).Value!.DemoMode.ShouldBeFalse();
        (await settings.GetProviderAsync("smtp", CancellationToken.None)).Error.ShouldNotBeNull();
        (await settings.UpdateProviderAsync("smtp", new DeliveryProviderForm { IsEnabled = true, Values = new() { ["SmtpServer"] = "x" } }, CancellationToken.None)).ShouldBeEmpty();

        _requested.Select(request => $"{request.Method} {request.Uri}").ShouldBe([
            "GET https://localhost:7028/api/admin/push-notification-settings",
            "POST https://localhost:7028/api/admin/push-notification-settings",
            "GET https://localhost:7028/api/admin/push-notification-settings/providers/smtp",
            "POST https://localhost:7028/api/admin/push-notification-settings/providers/smtp"]);
        _requested[1].Body!.ShouldContain("\"retryAttempts\":1");
        _requested[3].Body.ShouldBe("""{"isEnabled":true,"values":{"SmtpServer":"x"}}""");
    }

    private sealed class RecordingHandler(List<(HttpMethod Method, Uri? Uri, string? Body)> requested) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            requested.Add((request.Method, request.RequestUri, body));
            if (request.RequestUri!.AbsolutePath.EndsWith("/smtp", StringComparison.Ordinal))
            {
                return request.Method == HttpMethod.Get
                    ? new HttpResponseMessage(HttpStatusCode.NotFound) { RequestMessage = request, Content = new StringContent("""{"title":"Not found","status":404}""", Encoding.UTF8, "application/problem+json") }
                    : new HttpResponseMessage(HttpStatusCode.NoContent) { RequestMessage = request };
            }

            const string Answer = """
                {"demoMode":false,"settings":{"retryAttempts":4},"providers":[{"providerAssemblyQualifiedName":"Smtp, A","kind":"smtp","name":"SMTP Provider (Email)","isEnabled":true}]}
                """;
            return new HttpResponseMessage(HttpStatusCode.OK) { RequestMessage = request, Content = new StringContent(Answer, Encoding.UTF8, "application/json") };
        }
    }
}
