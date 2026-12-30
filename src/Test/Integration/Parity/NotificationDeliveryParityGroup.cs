namespace Deskizr.Test.Integration.Parity;

/// <summary>The delivery's parity tests share one fixture and run alone, as the other groups that start their own application.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class NotificationDeliveryParityGroup : ICollectionFixture<NotificationDeliveryParityFixture>
{
    public const string Name = "Parity with mail delivery";
}
