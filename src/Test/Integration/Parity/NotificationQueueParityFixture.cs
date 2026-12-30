namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// Both applications out of demo mode with e-mail notifications on (roadmap item P-021): the original registers its notification
/// handlers only at start, when its push notification settings say enabled and demo mode is off
/// (<c>App_Start/Startup.PushNotifications.cs:38-96</c>), so the settings stand in the database before the start, the same SQL on both.
/// The delivery interval is ten hours, so that the original's in-process scheduler, which runs once at start
/// (<c>InProcessPushNotificationScheduler.cs:26-29</c>), sends nothing while the tests read the queue; delivery is roadmap item P-022's.
/// The demo users get the destinations the original's demo data gives them (<c>DemoPushNotificationDataManager.cs:34-101</c>), the
/// regular user's notifications switched off.
/// </summary>
public sealed class NotificationQueueParityFixture : ParityFixture
{
    /// <summary>The settings and the demo users' destinations, the same SQL on both, and in the API test of the queue.</summary>
    public const string NotificationSettingsSql =
        """
        DELETE FROM notifications.TicketPushNotificationItems;
        DELETE FROM notifications.PushNotificationItems;
        DELETE FROM notifications.PushNotificationDestinations;
        DELETE FROM notifications.SubscriberPushNotificationSettings;
        DELETE FROM notifications.ApplicationPushNotificationSettings;
        INSERT INTO notifications.ApplicationPushNotificationSettings (ApplicationName, PushNotificationSettingsJson) VALUES (N'TicketDesk',
            N'{"DeliveryProviderSettings":[],"IsEnabled":true,"IsBackgroundQueueEnabled":true,"DeliveryIntervalMinutes":600,"RetryAttempts":5,"RetryIntervalMinutes":2,"AntiNoiseSettings":{"IsConsolidationEnabled":true,"InitialConsolidationDelayMinutes":2,"MaxConsolidationDelayMinutes":10,"ExcludeSubscriberEvents":true},"BroadcastSettings":{"BroadcastMode":0,"IsBroadcastEnabled":true,"SendToCustomEmailAddress":null,"SendToCustomEmailDisplayName":null}}');
        INSERT INTO notifications.SubscriberPushNotificationSettings (SubscriberId, IsEnabled) VALUES
            (N'64165817-9cb5-472f-8bfb-6a35ca54be6a', 1), (N'72bdddfb-805a-4883-94b9-aa494f5f52dc', 1), (N'17f78f38-fa68-445f-90de-38896140db28', 0);
        INSERT INTO notifications.PushNotificationDestinations (SubscriberName, DestinationAddress, DestinationType, SubscriberId) VALUES
            (N'Admin User', N'admin@example.com', N'email', N'64165817-9cb5-472f-8bfb-6a35ca54be6a'),
            (N'HelpDesk User', N'staff@example.com', N'email', N'72bdddfb-805a-4883-94b9-aa494f5f52dc'),
            (N'Regular User', N'user@example.com', N'email', N'17f78f38-fa68-445f-90de-38896140db28');
        """;

    protected override bool DemoMode => false;

    protected override string BeforeStartSql => NotificationSettingsSql;
}
