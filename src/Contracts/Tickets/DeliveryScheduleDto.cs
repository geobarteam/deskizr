namespace Deskizr.Contracts.Tickets;

/// <summary>Whether the push notification settings say on, and their delivery interval.</summary>
public sealed record DeliveryScheduleDto(bool IsEnabled, int DeliveryIntervalMinutes);
