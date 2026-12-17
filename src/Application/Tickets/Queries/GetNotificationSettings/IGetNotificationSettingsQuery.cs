using Deskizr.Application.Shared.Domain;
using Deskizr.Contracts.Tickets;
using LanguageExt;

namespace Deskizr.Application.Tickets.Queries.GetNotificationSettings;

/// <summary>The push notification settings page (roadmap item P-023).</summary>
public interface IGetNotificationSettingsQuery
{
    Task<Either<Error, NotificationSettingsDto>> Execute(Contracts.Tickets.GetNotificationSettings query, CancellationToken cancellationToken);
}
