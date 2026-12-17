namespace Deskizr.Contracts.Users;

/// <summary>A notification destination by its id, for the delivery of the queued notifications (roadmap item P-022).</summary>
public sealed record GetNotificationDestination(int DestinationId);
