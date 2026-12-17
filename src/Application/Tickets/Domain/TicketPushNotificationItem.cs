namespace Deskizr.Application.Tickets.Domain;

/// <summary>
/// A queued ticket notification: its item and the events it carries, and those cancelled since (<c>notifications.TicketPushNotificationItems</c>,
/// <c>Model/TicketPushNotificationItem.cs</c>), each list stored as ids joined by commas.
/// </summary>
public sealed class TicketPushNotificationItem
{
    public int PushNotificationItemId { get; set; }

    public required PushNotificationItem PushNotificationItem { get; set; }

    public string? TicketEventsList { get; set; }

    public string? CanceledEventsList { get; set; }

    public IReadOnlyList<int> TicketEvents => Ids(TicketEventsList);

    public IReadOnlyList<int> CanceledEvents => Ids(CanceledEventsList);

    /// <summary>
    /// The original's <c>TicketPushNotificationItem.AddNewEvent</c> (<c>TicketPushNotificationItem.cs:60-83</c>): the message replaced by the
    /// new one; a cancelled event moved to the cancelled ones, and the whole item cancelled when no event is left; another event added, and
    /// the send date moved out by the consolidation delay (<c>PushNotificationItem.GetSendDate</c>).
    /// </summary>
    public void AddEvent(int eventId, bool cancel, string message, AntiNoiseSettings antiNoise, bool subscriberEnabled, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(antiNoise);
        PushNotificationItem.MessageContent = message;
        if (cancel)
        {
            var events = TicketEvents.ToList();
            events.Remove(eventId);
            TicketEventsList = Join(events);
            CanceledEventsList = Join([.. CanceledEvents, eventId]);
            if (events.Count == 0)
            {
                PushNotificationItem.DeliveryStatus = PushNotificationItemStatus.Canceled;
                PushNotificationItem.ScheduledSendDate = null;
            }
        }
        else
        {
            TicketEventsList = Join([.. TicketEvents, eventId]);
            PushNotificationItem.ScheduledSendDate = ConsolidatedSendDate(antiNoise, subscriberEnabled, now);
        }
    }

    /// <summary>
    /// The original's <c>PushNotificationItem.GetSendDate</c> (<c>PushNotificationItem.cs:59-82</c>): left as it is unless the subscriber is
    /// on, consolidation is on and a send date is set; then the initial delay from now, cut so that the minutes part of the time waited so far
    /// and the delay stay within the maximum, as the original counts them.
    /// </summary>
    private DateTimeOffset? ConsolidatedSendDate(AntiNoiseSettings antiNoise, bool subscriberEnabled, DateTimeOffset now)
    {
        var item = PushNotificationItem;
        if (!subscriberEnabled || !antiNoise.IsConsolidationEnabled || !item.ScheduledSendDate.HasValue)
        {
            return item.ScheduledSendDate;
        }

        var waited = (now - item.CreatedDate).Minutes;
        var delay = Math.Min(antiNoise.InitialConsolidationDelayMinutes, antiNoise.MaxConsolidationDelayMinutes - waited);

        return now.AddMinutes(delay);
    }

    private static string Join(IEnumerable<int> ids) => string.Join(',', ids);

    private static int[] Ids(string? list) => string.IsNullOrEmpty(list) ? [] : [.. list.Split(',').Select(int.Parse)];
}
