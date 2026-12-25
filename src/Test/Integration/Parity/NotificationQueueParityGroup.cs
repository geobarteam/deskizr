namespace Deskizr.Test.Integration.Parity;

/// <summary>The notification queue's parity tests share one fixture and run alone, as the other groups that start their own application.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class NotificationQueueParityGroup : ICollectionFixture<NotificationQueueParityFixture>
{
    public const string Name = "Parity with notifications";
}
