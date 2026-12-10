using Shouldly;

namespace Deskizr.Test.Integration.Notifications;

/// <summary>
/// P-003, on the port only under DEV-5: the migration scripts create the push notification tables of the schema
/// <c>notifications</c> with a new database, where the original creates them on the first use of its push notification context
/// (<c>TicketDesk.PushNotifications/Migrations/Configuration.cs</c>, automatic migrations), which no parity test reaches before a user
/// signs in. The expected lines are the original's, read from its database after that first use (the same query as the parity
/// test of the <c>dbo</c> tables).
/// </summary>
public sealed class NotificationsSchemaTests(ApiFixture<Deskizr.Host.TicketDesk.Api.Program, NotificationsSchemaTests> api)
    : IClassFixture<ApiFixture<Deskizr.Host.TicketDesk.Api.Program, NotificationsSchemaTests>>
{
    [Fact]
    [Trait("Item", "P-003")]
    [Trait("Deviation", "DEV-5")]
    public async Task The_notification_tables_are_those_the_original_s_automatic_migrations_leave()
    {
        var columns = await Tickets.SeedDatabase.LinesAsync(api, """
            SELECT c.TABLE_NAME + '.' + c.COLUMN_NAME + ' ' + c.DATA_TYPE
              + CASE WHEN c.CHARACTER_MAXIMUM_LENGTH IS NULL THEN '' WHEN c.CHARACTER_MAXIMUM_LENGTH = -1 THEN '(max)' ELSE '(' + CAST(c.CHARACTER_MAXIMUM_LENGTH AS varchar(10)) + ')' END
              + CASE c.IS_NULLABLE WHEN 'YES' THEN ' null' ELSE ' not null' END
              + CASE WHEN COLUMNPROPERTY(OBJECT_ID(c.TABLE_SCHEMA + '.' + c.TABLE_NAME), c.COLUMN_NAME, 'IsIdentity') = 1 THEN ' identity' ELSE '' END
              + COALESCE(' default ' + c.COLUMN_DEFAULT, '')
            FROM INFORMATION_SCHEMA.COLUMNS c WHERE c.TABLE_SCHEMA = 'notifications' ORDER BY c.TABLE_NAME, c.ORDINAL_POSITION
            """);
        var keys = await Tickets.SeedDatabase.LinesAsync(api, """
            SELECT OBJECT_NAME(i.object_id) + ' ' + i.name + ' ' + i.type_desc COLLATE DATABASE_DEFAULT
              + CASE WHEN i.is_primary_key = 1 THEN ' primary key' WHEN i.is_unique = 1 THEN ' unique' ELSE '' END
              + ' (' + STRING_AGG(c.name, ',') WITHIN GROUP (ORDER BY ic.key_ordinal) + ')'
            FROM sys.indexes i
            JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
            JOIN sys.columns c ON c.object_id = i.object_id AND c.column_id = ic.column_id
            WHERE OBJECT_SCHEMA_NAME(i.object_id) = 'notifications'
            GROUP BY i.object_id, i.name, i.type_desc, i.is_unique, i.is_primary_key
            UNION ALL
            SELECT fk.name + ' ' + OBJECT_NAME(fk.parent_object_id) + '(' + STRING_AGG(pc.name, ',') WITHIN GROUP (ORDER BY k.constraint_column_id) + ') -> '
              + OBJECT_NAME(fk.referenced_object_id) + ' on delete ' + fk.delete_referential_action_desc COLLATE DATABASE_DEFAULT
            FROM sys.foreign_keys fk
            JOIN sys.foreign_key_columns k ON k.constraint_object_id = fk.object_id
            JOIN sys.columns pc ON pc.object_id = k.parent_object_id AND pc.column_id = k.parent_column_id
            WHERE OBJECT_SCHEMA_NAME(fk.parent_object_id) = 'notifications'
            GROUP BY fk.name, fk.parent_object_id, fk.referenced_object_id, fk.delete_referential_action_desc
            ORDER BY 1
            """);

        columns.ShouldBe(
        [
            "ApplicationPushNotificationSettings.ApplicationName nvarchar(128) not null",
            "ApplicationPushNotificationSettings.PushNotificationSettingsJson nvarchar(max) null",
            "PushNotificationDestinations.DestinationId int not null identity",
            "PushNotificationDestinations.SubscriberName nvarchar(100) null",
            "PushNotificationDestinations.DestinationAddress nvarchar(256) null",
            "PushNotificationDestinations.DestinationType nvarchar(50) null",
            "PushNotificationDestinations.SubscriberId nvarchar(256) null",
            "PushNotificationItems.ContentSourceId int not null",
            "PushNotificationItems.PushNotificationItemId int not null identity",
            "PushNotificationItems.ContentSourceType nvarchar(100) not null",
            "PushNotificationItems.SubscriberId nvarchar(256) not null",
            "PushNotificationItems.DestinationId int not null",
            "PushNotificationItems.CreatedDate datetimeoffset not null",
            "PushNotificationItems.ScheduledSendDate datetimeoffset null",
            "PushNotificationItems.DeliveryStatus int not null",
            "PushNotificationItems.RetryCount int not null",
            "PushNotificationItems.MessageContent nvarchar(max) null",
            "SubscriberPushNotificationSettings.SubscriberId nvarchar(256) not null",
            "SubscriberPushNotificationSettings.IsEnabled bit not null",
            "TicketPushNotificationItems.PushNotificationItemId int not null",
            "TicketPushNotificationItems.TicketEventsList nvarchar(max) null",
            "TicketPushNotificationItems.CanceledEventsList nvarchar(max) null",
        ]);
        keys.ShouldBe(
        [
            "ApplicationPushNotificationSettings PK_notifications.ApplicationPushNotificationSettings CLUSTERED primary key (ApplicationName)",
            "FK_notifications.PushNotificationDestinations_notifications.SubscriberPushNotificationSettings_SubscriberId PushNotificationDestinations(SubscriberId) -> SubscriberPushNotificationSettings on delete NO_ACTION",
            "FK_notifications.PushNotificationItems_notifications.PushNotificationDestinations_DestinationId PushNotificationItems(DestinationId) -> PushNotificationDestinations on delete CASCADE",
            "FK_notifications.TicketPushNotificationItems_notifications.PushNotificationItems_PushNotificationItemId TicketPushNotificationItems(PushNotificationItemId) -> PushNotificationItems on delete NO_ACTION",
            "PushNotificationDestinations IX_SubscriberDestination NONCLUSTERED unique (SubscriberName,DestinationAddress,DestinationType,SubscriberId)",
            "PushNotificationDestinations PK_notifications.PushNotificationDestinations CLUSTERED primary key (DestinationId)",
            "PushNotificationItems IX_PushNotificationTarget NONCLUSTERED (ContentSourceId,ContentSourceType,SubscriberId,DestinationId)",
            "PushNotificationItems PK_notifications.PushNotificationItems CLUSTERED primary key (PushNotificationItemId)",
            "SubscriberPushNotificationSettings PK_notifications.SubscriberPushNotificationSettings CLUSTERED primary key (SubscriberId)",
            "TicketPushNotificationItems IX_PushNotificationItemId NONCLUSTERED (PushNotificationItemId)",
            "TicketPushNotificationItems PK_notifications.TicketPushNotificationItems CLUSTERED primary key (PushNotificationItemId)",
        ]);
    }
}
