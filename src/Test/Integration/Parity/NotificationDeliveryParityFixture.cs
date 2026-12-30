namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// Both applications out of demo mode with e-mail notifications on and the SMTP delivery provider enabled, pointed at the local SMTP sink
/// (reference run Q-5) on port 2526, the same SQL on both before the start (roadmap item P-022). The delivery interval is one minute and
/// consolidation is off, so that an item is due at once and sent at the next round of the scheduler; the demo users get the
/// destinations of <see cref="NotificationQueueParityFixture"/>.
/// </summary>
public sealed class NotificationDeliveryParityFixture : ParityFixture
{
    /// <summary>The sink's port.</summary>
    public const int SinkPort = 2526;

    /// <summary>The settings with the SMTP provider on the sink, the same SQL on both, and in the API test of the delivery.</summary>
    public static readonly string DeliverySettingsSql = NotificationQueueParityFixture.NotificationSettingsSql.Replace(
        """{"DeliveryProviderSettings":[],"IsEnabled":true,"IsBackgroundQueueEnabled":true,"DeliveryIntervalMinutes":600,"RetryAttempts":5,"RetryIntervalMinutes":2,"AntiNoiseSettings":{"IsConsolidationEnabled":true""",
        """{"DeliveryProviderSettings":[{"ProviderAssemblyQualifiedName":"TicketDesk.PushNotifications.Delivery.SmtpDeliveryProvider, TicketDesk.PushNotifications","IsEnabled":true,"ProviderConfigurationData":{"SmtpServer":"localhost","SmtpPort":2526,"EnableSsl":false,"SmtpUserName":null,"SmtpPassword":null,"SmtpFromAddress":"helpdesk@example.com","SmtpFromDisplayName":"TicketDesk"}}],"IsEnabled":true,"IsBackgroundQueueEnabled":true,"DeliveryIntervalMinutes":1,"RetryAttempts":5,"RetryIntervalMinutes":2,"AntiNoiseSettings":{"IsConsolidationEnabled":false""",
        StringComparison.Ordinal);

    public SmtpSink Sink { get; } = new(SinkPort);

    protected override bool DemoMode => false;

    protected override string BeforeStartSql => DeliverySettingsSql;
}
