using System.Text.RegularExpressions;
using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client.Shared.Services;
using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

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
