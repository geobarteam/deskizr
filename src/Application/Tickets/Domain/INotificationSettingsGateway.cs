namespace Deskizr.Application.Tickets.Domain;

/// <summary>
/// The gateway to the API's background notification work: the push notification settings changed, so the queue and the delivery read them
/// again, as the original's restart after the settings' save does (<c>PushNotificationSettingsController.cs:70</c>).
/// </summary>
public interface INotificationSettingsGateway
{
    void Changed();
}
