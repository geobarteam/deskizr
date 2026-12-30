namespace Deskizr.Contracts.Users;

/// <summary>A notification destination: its type (<c>email</c>), its address and the subscriber's name the mail is addressed to.</summary>
public sealed record NotificationDestinationDto(int DestinationId, string? DestinationType, string? DestinationAddress, string? SubscriberName);
