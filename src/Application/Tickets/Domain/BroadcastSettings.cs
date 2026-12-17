namespace Deskizr.Application.Tickets.Domain;

/// <summary>The new ticket broadcast's settings (<c>ApplicationPushNotificationSetting.BroadcastSetting</c>): the custom address when its mode is 1.</summary>
public sealed record BroadcastSettings(bool IsBroadcastEnabled, bool ToCustomAddress, string? CustomAddress, string? CustomDisplayName);
