namespace Deskizr.Application.Tickets.Domain;

/// <summary>A subscriber's notification settings as the queue needs them: on or off, and their destinations.</summary>
public sealed record NotificationSubscriber(string SubscriberId, bool IsEnabled, IReadOnlyList<int> DestinationIds);
