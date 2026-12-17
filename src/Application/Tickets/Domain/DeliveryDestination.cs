namespace Deskizr.Application.Tickets.Domain;

/// <summary>Where a queued item goes: the destination's type, its address and the subscriber's name the mail is addressed to.</summary>
public sealed record DeliveryDestination(string? DestinationType, string? DestinationAddress, string? SubscriberName);
