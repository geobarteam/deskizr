using Deskizr.Application.Shared.Domain;
using Deskizr.Contracts.Tickets;
using LanguageExt;

namespace Deskizr.Application.Tickets.Handlers.EnsurePushNotificationSettings;

/// <summary>The push notification settings at the API's start (roadmap item P-021).</summary>
public interface IEnsurePushNotificationSettingsHandler
{
    Task<Either<Error, PushNotificationSettingsDto>> Handle(Contracts.Tickets.EnsurePushNotificationSettings command, CancellationToken cancellationToken);
}
