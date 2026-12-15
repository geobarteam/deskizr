using System.Globalization;
using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Contracts.Tickets;
using LanguageExt;
using Microsoft.EntityFrameworkCore;
using Strings = Deskizr.Contracts.Localization.PushNotifications.Strings;

namespace Deskizr.Application.Tickets.Queries.GetNotificationSettings;

/// <summary>The push notification settings page (roadmap item P-023).</summary>
public interface IGetNotificationSettingsQuery
{
    Task<Either<Error, NotificationSettingsDto>> Execute(Contracts.Tickets.GetNotificationSettings query, CancellationToken cancellationToken);
}

/// <summary>
/// The original's <c>PushNotificationSettingsController.Index</c> and its view (<c>Views/PushNotificationSettings/Index.cshtml</c>,
/// <c>ListDeliveryProviderSettings.cshtml</c>): the stored settings (the defaults while none are stored), the stored site root URL (empty
/// when none is; the page offers the current one then), and every delivery provider with whether it is on.
/// </summary>
public sealed class GetNotificationSettingsQuery(IReadOnlyDataStore store) : IGetNotificationSettingsQuery
{
    public async Task<Either<Error, NotificationSettingsDto>> Execute(Contracts.Tickets.GetNotificationSettings query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var settingsJson = (await store.Query<ApplicationPushNotificationSetting>()
            .SingleOrDefaultAsync(settings => settings.ApplicationName == ApplicationPushNotificationSetting.TicketDesk, cancellationToken))?.SettingsJson;
        var siteRoot = (await store.Query<ApplicationSetting>()
            .SingleOrDefaultAsync(settings => settings.ApplicationName == ApplicationSetting.TicketDesk, cancellationToken))?.DefaultSiteRootUrl() ?? string.Empty;
        var values = NotificationSettingsRules.Values(settingsJson);
        var form = new NotificationSettingsForm
        {
            IsEnabled = values.IsEnabled,
            IsBackgroundQueueEnabled = values.IsBackgroundQueueEnabled,
            SiteRootUrl = siteRoot,
            DeliveryIntervalMinutes = values.DeliveryIntervalMinutes,
            RetryAttempts = values.RetryAttempts,
            RetryIntervalMinutes = values.RetryIntervalMinutes,
            IsBroadcastEnabled = values.IsBroadcastEnabled,
            BroadcastMode = values.BroadcastMode,
            SendToCustomEmailAddress = values.SendToCustomEmailAddress,
            SendToCustomEmailDisplayName = values.SendToCustomEmailDisplayName,
            ExcludeSubscriberEvents = values.ExcludeSubscriberEvents,
            IsConsolidationEnabled = values.IsConsolidationEnabled,
            InitialConsolidationDelayMinutes = values.InitialConsolidationDelayMinutes,
            MaxConsolidationDelayMinutes = values.MaxConsolidationDelayMinutes,
        };
        DeliveryProviderDto[] providers = [.. NotificationSettingsRules.Providers(settingsJson)
            .Select(provider => new DeliveryProviderDto(provider.Type.AssemblyQualifiedName, provider.Type.Key, Text(provider.Type.NameKey)!, provider.IsEnabled))];
        return new NotificationSettingsDto(query.DemoMode, form, providers);
    }

    /// <summary>A text of the push notification resources, in the request's culture.</summary>
    internal static string? Text(string? key) => key is null ? null : Strings.ResourceManager.GetString(key, CultureInfo.CurrentUICulture);
}
