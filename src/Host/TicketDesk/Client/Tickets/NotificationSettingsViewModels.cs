using System.Text.RegularExpressions;
using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client.Shared.Services;
using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>The push notification settings' calls to the API (roadmap item P-023), answering a result in place of an exception.</summary>
public interface INotificationSettingsServiceDelegate
{
    Task<ServiceResult<NotificationSettingsDto>> GetAsync(CancellationToken cancellationToken);

    Task<ServiceResult<NotificationSettingsDto>> UpdateAsync(NotificationSettingsForm settings, CancellationToken cancellationToken);

    Task<ServiceResult<DeliveryProviderConfigurationDto>> GetProviderAsync(string kind, CancellationToken cancellationToken);

    /// <summary>The API's refusal, each message with its field; none when the configuration was saved.</summary>
    Task<IReadOnlyList<KeyValuePair<string, string>>> UpdateProviderAsync(string kind, DeliveryProviderForm form, CancellationToken cancellationToken);
}

public sealed class NotificationSettingsServiceDelegate(INotificationSettingsApi api) : INotificationSettingsServiceDelegate
{
    public Task<ServiceResult<NotificationSettingsDto>> GetAsync(CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.GetAsync(cancellationToken));

    public Task<ServiceResult<NotificationSettingsDto>> UpdateAsync(NotificationSettingsForm settings, CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.UpdateAsync(settings, cancellationToken));

    public Task<ServiceResult<DeliveryProviderConfigurationDto>> GetProviderAsync(string kind, CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.GetProviderAsync(kind, cancellationToken));

    public Task<IReadOnlyList<KeyValuePair<string, string>>> UpdateProviderAsync(string kind, DeliveryProviderForm form, CancellationToken cancellationToken) =>
        ServiceCalls.FieldRefusalAsync(() => api.UpdateProviderAsync(kind, form, cancellationToken));
}

/// <summary>
/// The push notification settings page (the original's <c>PushNotificationSettingsController.Index</c> and <c>Views/PushNotificationSettings/Index.cshtml</c>):
/// in demo mode only its alert; otherwise the stored settings, the delivery providers with their Configure links, and the site root URL,
/// the current one when none is stored. A save checks the site root URL as the page's script does, sends the form and shows the page again
/// with "Settings saved!", and the warning when notifications are on with no provider enabled. Settings the API cannot give or save show the
/// error page, as the original's failing action does.
/// </summary>
public interface INotificationSettingsViewModel
{
    NotificationSettingsForm Model { get; }

    bool Loaded { get; }

    bool DemoMode { get; }

    bool Saved { get; }

    /// <summary>The page's notifications are on and no provider is enabled (<c>Index.cshtml:98-101</c>).</summary>
    bool ProviderRequired { get; }

    IReadOnlyList<DeliveryProviderDto> Providers { get; }

    /// <summary>The site root URL's message, null while it is a URL.</summary>
    string? SiteRootUrlError { get; }

    Task LoadAsync();

    /// <summary>The current root URL in the site root URL's place (<c>Index.cshtml:29-31</c>).</summary>
    void UseCurrentUrl();

    /// <summary>The form sent when <paramref name="formValid"/> and its site root URL is a URL.</summary>
    Task SubmitAsync(bool formValid);
}

public sealed partial class NotificationSettingsViewModel(INotificationSettingsServiceDelegate settings, NavigationManager navigation) : INotificationSettingsViewModel
{
    public NotificationSettingsForm Model { get; private set; } = new();

    public bool Loaded { get; private set; }

    public bool DemoMode { get; private set; }

    public bool Saved { get; private set; }

    public bool ProviderRequired { get; private set; }

    public IReadOnlyList<DeliveryProviderDto> Providers { get; private set; } = [];

    public string? SiteRootUrlError { get; private set; }

    /// <summary>The application's own root: its address without the last slash (<c>PushNotificationSettingsController.cs:177-180</c>).</summary>
    private string CurrentRoot => navigation.BaseUri.TrimEnd('/');

    public async Task LoadAsync() => Show(Done(await settings.GetAsync(CancellationToken.None)));

    public void UseCurrentUrl() => Model.SiteRootUrl = CurrentRoot;

    public async Task SubmitAsync(bool formValid)
    {
        SiteRootUrlError = string.IsNullOrEmpty(Model.SiteRootUrl) || SiteRootUrl().IsMatch(Model.SiteRootUrl)
            ? null
            : Contracts.Localization.Views.PushNotificationSettings.Index.SiteRootUrl_Validation;
        if (!formValid || SiteRootUrlError is not null)
        {
            return;
        }

        Show(Done(await settings.UpdateAsync(Model, CancellationToken.None)));
        Saved = true;
    }

    private void Show(NotificationSettingsDto page)
    {
        DemoMode = page.DemoMode;
        Providers = page.Providers;
        Model = page.Settings with { SiteRootUrl = string.IsNullOrEmpty(page.Settings.SiteRootUrl) ? CurrentRoot : page.Settings.SiteRootUrl };
        ProviderRequired = page.Settings.IsEnabled && !page.Providers.Any(provider => provider.IsEnabled);
        Loaded = true;
    }

    private static T Done<T>(ServiceResult<T> result) =>
        result.Error is { } error ? throw new InvalidOperationException(error) : result.Value!;

    /// <summary>The page's own URL check (<c>Index.cshtml:33-39</c>), which takes a local address with its port.</summary>
    [GeneratedRegex(@"^https?:\/\/\w+(\.\w+)*(:[0-9]+)?\/?(\/[.\w]*)*$")]
    private static partial Regex SiteRootUrl();
}

/// <summary>
/// A delivery provider's configuration page (the original's <c>ConfigureDeliveryProvider</c> and <c>ConfigureDeliveryProvider.cshtml</c>),
/// opened with the type name the original stores: its fields as stored, a password never (DEV-19). A save goes back to the settings, or
/// shows each of the API's messages at its field. A type name the original does not have, or a configuration the API cannot give, shows
/// the error page.
/// </summary>
public interface IConfigureDeliveryProviderViewModel
{
    DeliveryProviderConfigurationDto? Page { get; }

    bool IsEnabled { get; set; }

    /// <summary>Each field's value by its name, a checkbox <c>true</c> or <c>false</c>.</summary>
    Dictionary<string, string?> Values { get; }

    /// <summary>The API's message of each field it refused.</summary>
    IReadOnlyDictionary<string, string> Errors { get; }

    Task LoadAsync(string? providerAssemblyQualifiedName);

    Task SubmitAsync();
}

public sealed class ConfigureDeliveryProviderViewModel(INotificationSettingsServiceDelegate settings, NavigationManager navigation) : IConfigureDeliveryProviderViewModel
{
    private string _kind = string.Empty;

    public DeliveryProviderConfigurationDto? Page { get; private set; }

    public bool IsEnabled { get; set; }

    public Dictionary<string, string?> Values { get; } = [];

    public IReadOnlyDictionary<string, string> Errors { get; private set; } = new Dictionary<string, string>();

    public async Task LoadAsync(string? providerAssemblyQualifiedName)
    {
        _kind = providerAssemblyQualifiedName?.Split(',')[0].Trim() switch
        {
            "TicketDesk.PushNotifications.Delivery.SmtpDeliveryProvider" => "smtp",
            "TicketDesk.PushNotifications.Delivery.SendGridDeliveryProvider" => "sendgrid",
            _ => throw new InvalidOperationException("No such delivery provider."),
        };
        var result = await settings.GetProviderAsync(_kind, CancellationToken.None);
        Page = result.Error is { } error ? throw new InvalidOperationException(error) : result.Value!;
        IsEnabled = Page.IsEnabled;
        Values.Clear();
        foreach (var field in Page.Fields)
        {
            Values[field.Name] = field.Value;
        }
    }

    public async Task SubmitAsync()
    {
        var refused = await settings.UpdateProviderAsync(_kind, new DeliveryProviderForm { IsEnabled = IsEnabled, Values = new(Values) }, CancellationToken.None);
        if (refused.Count == 0)
        {
            navigation.NavigateTo("/admin/push-notification-settings");
            return;
        }

        Errors = refused.GroupBy(entry => entry.Key).ToDictionary(group => group.Key, group => group.First().Value);
    }
}
