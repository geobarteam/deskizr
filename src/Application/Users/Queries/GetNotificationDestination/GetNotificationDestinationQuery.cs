using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Users.Domain;
using Deskizr.Contracts.Users;
using LanguageExt;
using Microsoft.EntityFrameworkCore;

namespace Deskizr.Application.Users.Queries.GetNotificationDestination;

/// <summary>A notification destination, for the delivery of the queued notifications (roadmap item P-022).</summary>
public interface IGetNotificationDestinationQuery
{
    /// <summary>The destination; not found for an id no destination has.</summary>
    Task<Either<Error, NotificationDestinationDto>> Execute(Contracts.Users.GetNotificationDestination query, CancellationToken cancellationToken);
}

/// <summary>The original's <c>Include(n => n.Destination)</c> of the item due (<c>PushNotificationDeliveryManager.cs:104-106</c>).</summary>
public sealed class GetNotificationDestinationQuery(IReadOnlyDataStore store) : IGetNotificationDestinationQuery
{
    public async Task<Either<Error, NotificationDestinationDto>> Execute(Contracts.Users.GetNotificationDestination query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var destination = await store.Query<NotificationDestination>().SingleOrDefaultAsync(found => found.DestinationId == query.DestinationId, cancellationToken);
        return destination is null
            ? Error.NotFound($"No notification destination {query.DestinationId}.")
            : new NotificationDestinationDto(destination.DestinationId, destination.DestinationType, destination.DestinationAddress, destination.SubscriberName);
    }
}
