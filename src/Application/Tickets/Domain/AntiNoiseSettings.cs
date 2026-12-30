namespace Deskizr.Application.Tickets.Domain;

/// <summary>The anti-noise settings (<c>ApplicationPushNotificationSetting.AntiNoiseSetting</c>).</summary>
public sealed record AntiNoiseSettings(bool IsConsolidationEnabled, int InitialConsolidationDelayMinutes, int MaxConsolidationDelayMinutes, bool ExcludeSubscriberEvents);
