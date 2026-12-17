using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Users.Domain;
using Deskizr.Contracts.Users;
using LanguageExt;
using Microsoft.EntityFrameworkCore;

namespace Deskizr.Application.Users.Queries.GetNotificationSubscriber;

/// <summary>A subscriber's notification settings, for the notification queue (roadmap item P-021).</summary>
public interface IGetNotificationSubscriberQuery
{
    Task<Either<Error, NotificationSubscriberDto>> Execute(Contracts.Users.GetNotificationSubscriber query, CancellationToken cancellationToken);
}

/// <summary>
/// The original's <c>GetSettingsForUser</c> (<c>Model/Extensions/UserPushNotificationSettingsExtensions.cs:27-32</c>): the stored settings,
/// or the defaults when the subscriber has none, which are on and have no destination (<c>SubscriberNotificationSetting.cs:25-29</c>).
/// </summary>
public sealed class GetNotificationSubscriberQuery(IReadOnlyDataStore store) : IGetNotificationSubscriberQuery
{
    public async Task<Either<Error, NotificationSubscriberDto>> Execute(Contracts.Users.GetNotificationSubscriber query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var settings = await store.Query<SubscriberNotificationSetting>().Include(found => found.Destinations)
            .SingleOrDefaultAsync(found => found.SubscriberId == query.SubscriberId, cancellationToken);
        return settings is null
            ? new NotificationSubscriberDto(query.SubscriberId, true, [])
            : new NotificationSubscriberDto(settings.SubscriberId, settings.IsEnabled, [.. settings.Destinations.Select(destination => destination.DestinationId)]);
    }
}
