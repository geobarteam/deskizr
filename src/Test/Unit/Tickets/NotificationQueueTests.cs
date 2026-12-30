using Deskizr.Application.Tickets.Domain;
using Shouldly;

namespace Deskizr.Test.Unit.Tickets;

/// <summary>
/// Roadmap item P-021: the notification queue's rules (<c>TicketDesk.PushNotifications/Model/</c>), each case its own row. Written after
/// the code, for the mutation check's survivors (T-2).
/// </summary>
public sealed class NotificationQueueTests
{
    private static readonly DateTimeOffset s_now = new(2026, 3, 2, 10, 0, 0, TimeSpan.Zero);

    private static readonly AntiNoiseSettings s_consolidated = new(true, 2, 10, true);

    [Theory]
    [Trait("Item", "P-021")]
    [InlineData(null, "False True 2 10 True True False - -")]
    [InlineData("""{"IsEnabled":true,"AntiNoiseSettings":{"IsConsolidationEnabled":false,"InitialConsolidationDelayMinutes":3,"MaxConsolidationDelayMinutes":7,"ExcludeSubscriberEvents":false},"BroadcastSettings":{"BroadcastMode":1,"IsBroadcastEnabled":false,"SendToCustomEmailAddress":"desk@example.org","SendToCustomEmailDisplayName":"Desk"}}""", "True False 3 7 False False True desk@example.org Desk")]
    [InlineData("""{"IsEnabled":true}""", "True True 2 10 True True False - -")]
    [InlineData("""{"BroadcastSettings":{"BroadcastMode":0}}""", "False True 2 10 True True False - -")]
    public void The_settings_are_read_from_their_json_with_the_originals_defaults(string? json, string expected)
    {
        var settings = new ApplicationPushNotificationSetting { ApplicationName = ApplicationPushNotificationSetting.TicketDesk, SettingsJson = json }.Settings();

        var (antiNoise, broadcast) = (settings.AntiNoise, settings.Broadcast);
        string.Join(' ', settings.IsEnabled, antiNoise.IsConsolidationEnabled, antiNoise.InitialConsolidationDelayMinutes, antiNoise.MaxConsolidationDelayMinutes,
                antiNoise.ExcludeSubscriberEvents, broadcast.IsBroadcastEnabled, broadcast.ToCustomAddress, broadcast.CustomAddress ?? "-", broadcast.CustomDisplayName ?? "-")
            .ShouldBe(expected);
    }

    [Theory]
    [Trait("Item", "P-021")]
    [InlineData(true, false, true, "Scheduled 2 7 -")]
    [InlineData(true, false, false, "Scheduled 0 7 -")]
    [InlineData(true, true, true, "Canceled none - 7")]
    [InlineData(false, false, true, "Disabled none 7 -")]
    [InlineData(false, true, true, "Disabled none - 7")]
    public void A_new_event_item_per_destination(bool subscriberEnabled, bool cancel, bool consolidation, string expected)
    {
        var note = new QueuedEventNotification(5, 7, "user-1", cancel, "Screen flickers");
        var subscriber = new NotificationSubscriber("user-1", subscriberEnabled, [11, 12]);

        var items = NotificationQueueRules.NewEventItems(note, cancel, "{}", subscriber, s_consolidated with { IsConsolidationEnabled = consolidation }, s_now);

        items.Select(item => item.PushNotificationItem.DestinationId).ShouldBe([11, 12]);
        items.ShouldAllBe(item => item.PushNotificationItem.ContentSourceId == 5 && item.PushNotificationItem.ContentSourceType == "ticket"
            && item.PushNotificationItem.SubscriberId == "user-1" && item.PushNotificationItem.CreatedDate == s_now && item.PushNotificationItem.MessageContent == "{}");
        Describe(items[0]).ShouldBe(expected);
    }

    [Theory]
    [Trait("Item", "P-021")]
    [InlineData(true, "Scheduled 0")]
    [InlineData(false, "Disabled 0")]
    public void A_new_ticket_item_per_destination_of_the_broadcast_sent_at_once(bool broadcastEnabled, string expected)
    {
        var items = NotificationQueueRules.NewTicketItems(5, "{}", new NotificationSubscriber("new ticket broadcast", broadcastEnabled, [3, 4]), s_now);

        items.Select(item => item.DestinationId).ShouldBe([3, 4]);
        items.ShouldAllBe(item => item.ContentSourceType == "new ticket" && item.SubscriberId == "new ticket broadcast" && item.ContentSourceId == 5 && item.RetryCount == 0);
        $"{items[0].DeliveryStatus} {(items[0].ScheduledSendDate - s_now)!.Value.TotalMinutes}".ShouldBe(expected);
    }

    [Theory]
    [Trait("Item", "P-021")]
    [InlineData("7", 8, false, true, true, 0, "Scheduled 2 7,8 -")]
    [InlineData("7", 8, false, true, true, 9, "Scheduled 1 7,8 -")]
    [InlineData("7", 8, false, true, true, 75, "Scheduled -5 7,8 -")]
    [InlineData("7", 8, false, false, true, 3, "Scheduled 1 7,8 -")]
    [InlineData("7", 8, false, true, false, 3, "Scheduled 1 7,8 -")]
    [InlineData("7,8", 8, true, true, true, 0, "Scheduled 1 7 8")]
    [InlineData("8", 8, true, true, true, 0, "Canceled none - 8")]
    public void A_later_event_joins_the_scheduled_item(string events, int eventId, bool cancel, bool subscriberEnabled, bool consolidation, int waitedMinutes, string expected)
    {
        var created = s_now.AddMinutes(-waitedMinutes);
        var item = new TicketPushNotificationItem
        {
            PushNotificationItem = new PushNotificationItem
            {
                ContentSourceType = "ticket",
                SubscriberId = "user-1",
                CreatedDate = created,
                ScheduledSendDate = s_now.AddMinutes(1),
                MessageContent = "old",
            },
            TicketEventsList = events,
            CanceledEventsList = string.Empty,
        };

        item.AddEvent(eventId, cancel, "new", s_consolidated with { IsConsolidationEnabled = consolidation }, subscriberEnabled, s_now);

        item.PushNotificationItem.MessageContent.ShouldBe("new");
        Describe(item).ShouldBe(expected);
    }

    [Fact]
    [Trait("Item", "P-021")]
    public void An_item_without_a_send_date_keeps_none()
    {
        var item = new TicketPushNotificationItem
        {
            PushNotificationItem = new PushNotificationItem { ContentSourceType = "ticket", SubscriberId = "user-1", CreatedDate = s_now },
            TicketEventsList = "7",
        };

        item.AddEvent(8, false, "new", s_consolidated, true, s_now);

        item.PushNotificationItem.ScheduledSendDate.ShouldBeNull();
        item.TicketEvents.ShouldBe([7, 8]);
    }

    [Fact]
    [Trait("Item", "P-021")]
    public void The_queued_mail_is_json_with_what_its_rendering_needs()
    {
        NotificationQueueRules.Message("[New] Ticket #5 : Screen", 5, true, false)
            .ShouldBe("""{"Subject":"[New] Ticket #5 : Screen","TicketId":5,"ForNewTicket":true,"IsMultiProject":false}""");
    }

    /// <summary>The status, the minutes from now to the send date (or none), the events and the cancelled events (a dash for none).</summary>
    private static string Describe(TicketPushNotificationItem item)
    {
        var send = item.PushNotificationItem.ScheduledSendDate is { } date ? ((int)(date - s_now).TotalMinutes).ToString(System.Globalization.CultureInfo.InvariantCulture) : "none";
        var events = item.TicketEvents.Count == 0 ? "-" : string.Join(',', item.TicketEvents);
        var canceled = item.CanceledEvents.Count == 0 ? "-" : string.Join(',', item.CanceledEvents);
        return $"{item.PushNotificationItem.DeliveryStatus} {send} {events} {canceled}";
    }

    /// <summary>DEV-47: a subject on one line; a mail queued without a subject is sent with an empty one.</summary>
    [Theory]
    [Trait("Item", "P-022")]
    [Trait("Deviation", "DEV-47")]
    [InlineData(null, "")]
    [InlineData("Ticket #7 : Printer jams", "Ticket #7 : Printer jams")]
    [InlineData("\r\nTicket #7\n", "Ticket #7")]
    public void A_subject_is_put_on_one_line(string? subject, string expected) =>
        NotificationQueueRules.OneLine(subject).ShouldBe(expected);
}
