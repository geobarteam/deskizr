namespace Deskizr.Application.Tickets.Domain;

/// <summary>What the push notification settings page saves (<c>ApplicationPushNotificationSetting.cs</c>): every value of its form, a text left empty as null.</summary>
public sealed record NotificationSettingsValues(
    bool IsEnabled,
    bool IsBackgroundQueueEnabled,
    int DeliveryIntervalMinutes,
    int RetryAttempts,
    int RetryIntervalMinutes,
    bool IsBroadcastEnabled,
    int BroadcastMode,
    string? SendToCustomEmailAddress,
    string? SendToCustomEmailDisplayName,
    bool ExcludeSubscriberEvents,
    bool IsConsolidationEnabled,
    int InitialConsolidationDelayMinutes,
    int MaxConsolidationDelayMinutes);
