using Deskizr.Application.Tickets.Domain;

namespace Deskizr.Application.Tickets.Infrastructure;

/// <summary>Each save of the push notification settings raises the signal.</summary>
public sealed class NotificationSettingsSignalGateway(NotificationSettingsSignal signal) : INotificationSettingsGateway
{
    public void Changed() => signal.Raise();
}
