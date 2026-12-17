using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Contracts.Tickets;
using LanguageExt;

namespace Deskizr.Application.Tickets.Handlers.EnsurePushNotificationSettings;

/// <summary>The push notification settings at the API's start (roadmap item P-021).</summary>
public interface IEnsurePushNotificationSettingsHandler
{
    Task<Either<Error, PushNotificationSettingsDto>> Handle(Contracts.Tickets.EnsurePushNotificationSettings command, CancellationToken cancellationToken);
}

/// <summary>
/// The original's <c>TdPushNotificationContext.TicketDeskPushNotificationSettings</c> getter (<c>TdPushNotificationContext.cs:69-89</c>) as
/// its start reads it (<c>Startup.PushNotifications.cs:57</c>): the stored settings, or the defaults stored first when there are none.
/// </summary>
public sealed class EnsurePushNotificationSettingsHandler(INotificationQueueRepository queue, IUnitOfWork unitOfWork) : IEnsurePushNotificationSettingsHandler
{
    public async Task<Either<Error, PushNotificationSettingsDto>> Handle(Contracts.Tickets.EnsurePushNotificationSettings command, CancellationToken cancellationToken)
    {
        var stored = await queue.SettingsAsync(cancellationToken);
        if (stored is null)
        {
            stored = new ApplicationPushNotificationSetting { ApplicationName = ApplicationPushNotificationSetting.TicketDesk, SettingsJson = ApplicationPushNotificationSetting.DefaultJson };
            queue.Add(stored);
            await unitOfWork.SaveAsync(cancellationToken);
        }

        var settings = stored.Settings();
        var broadcast = settings.Broadcast;
        return new PushNotificationSettingsDto(settings.IsEnabled, broadcast.IsBroadcastEnabled, broadcast.ToCustomAddress, broadcast.CustomAddress, broadcast.CustomDisplayName);
    }
}
