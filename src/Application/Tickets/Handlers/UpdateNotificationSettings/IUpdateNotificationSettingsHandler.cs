using Deskizr.Application.Shared.Domain;
using Deskizr.Contracts.Tickets;
using LanguageExt;

namespace Deskizr.Application.Tickets.Handlers.UpdateNotificationSettings;

/// <summary>The push notification settings saved (roadmap item P-023).</summary>
public interface IUpdateNotificationSettingsHandler
{
    /// <summary>The page again, as the original shows it after its post.</summary>
    Task<Either<Error, NotificationSettingsDto>> Handle(Contracts.Tickets.UpdateNotificationSettings command, CancellationToken cancellationToken);
}
