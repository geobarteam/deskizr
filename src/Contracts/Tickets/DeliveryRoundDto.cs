namespace Deskizr.Contracts.Tickets;

/// <summary>
/// A round of the delivery: whether the push notification settings say on, the delivery interval they name, and how many items the round
/// delivered or settled.
/// </summary>
public sealed record DeliveryRoundDto(bool IsEnabled, int DeliveryIntervalMinutes, int Delivered);
