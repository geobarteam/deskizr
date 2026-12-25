namespace Deskizr.Contracts.Tickets;

/// <summary>
/// "Remove Demo Data" for the domain and the push notifications (roadmap item P-025; the original's <c>DemoDataManager.RemoveAllData</c>
/// and <c>DemoPushNotificationDataManager.RemoveAllPushNotificationData</c>): every ticket and its parts, every project but Default, the
/// user settings, the notification settings and queue, and both settings rows back at their defaults.
/// </summary>
public sealed record RemoveAllData;
