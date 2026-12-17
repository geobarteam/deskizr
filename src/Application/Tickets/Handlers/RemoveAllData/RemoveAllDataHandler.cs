using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using LanguageExt;

namespace Deskizr.Application.Tickets.Handlers.RemoveAllData;

/// <summary>"Remove Demo Data" for the domain and the push notifications (roadmap item P-025).</summary>
public interface IRemoveAllDataHandler
{
    Task<Either<Error, Unit>> Handle(Contracts.Tickets.RemoveAllData command, CancellationToken cancellationToken);
}

/// <summary>
/// The original's <c>DemoDataManager.RemoveAllData</c> (<c>DemoDataManager.cs:24-36</c>) and
/// <c>DemoPushNotificationDataManager.RemoveAllPushNotificationData</c> (<c>DemoPushNotificationDataManager.cs:20-32</c>): every ticket and
/// its parts, the user settings, every project but Default, the notification queue, destinations and settings; TicketDesk's settings and the
/// push notification settings stored again at their defaults. The notification work reads its settings again, as after the original's
/// restart (DEV-21).
/// </summary>
public sealed class RemoveAllDataHandler(
    ITicketDataRepository data, INotificationQueueRepository notifications, INotificationSettingsGateway settingsChanged, IUnitOfWork unitOfWork)
    : IRemoveAllDataHandler
{
    public async Task<Either<Error, Unit>> Handle(Contracts.Tickets.RemoveAllData command, CancellationToken cancellationToken)
    {
        await data.RemoveAllDataAsync(cancellationToken);
        await data.RemoveAllPushNotificationDataAsync(cancellationToken);
        data.Add(ApplicationSetting.Default());
        notifications.Add(new ApplicationPushNotificationSetting
        {
            ApplicationName = ApplicationPushNotificationSetting.TicketDesk,
            SettingsJson = ApplicationPushNotificationSetting.DefaultJson,
        });
        await unitOfWork.SaveAsync(cancellationToken);
        settingsChanged.Changed();
        return Unit.Default;
    }
}
