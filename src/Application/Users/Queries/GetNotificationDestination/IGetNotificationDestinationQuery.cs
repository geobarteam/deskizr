using Deskizr.Application.Shared.Domain;
using Deskizr.Contracts.Users;
using LanguageExt;

namespace Deskizr.Application.Users.Queries.GetNotificationDestination;

/// <summary>A notification destination, for the delivery of the queued notifications (roadmap item P-022).</summary>
public interface IGetNotificationDestinationQuery
{
    /// <summary>The destination; not found for an id no destination has.</summary>
    Task<Either<Error, NotificationDestinationDto>> Execute(Contracts.Users.GetNotificationDestination query, CancellationToken cancellationToken);
}
