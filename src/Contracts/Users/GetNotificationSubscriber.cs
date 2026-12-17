namespace Deskizr.Contracts.Users;

/// <summary>A subscriber's notification settings (roadmap item P-021): a user's id, or the new ticket broadcast's.</summary>
public sealed record GetNotificationSubscriber(string SubscriberId);
