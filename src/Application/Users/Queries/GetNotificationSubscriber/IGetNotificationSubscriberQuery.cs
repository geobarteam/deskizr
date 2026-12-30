using Deskizr.Application.Shared.Domain;
using Deskizr.Contracts.Users;
using LanguageExt;

namespace Deskizr.Application.Users.Queries.GetNotificationSubscriber;

/// <summary>A subscriber's notification settings, for the notification queue (roadmap item P-021).</summary>
public interface IGetNotificationSubscriberQuery
{
    Task<Either<Error, NotificationSubscriberDto>> Execute(Contracts.Users.GetNotificationSubscriber query, CancellationToken cancellationToken);
}
