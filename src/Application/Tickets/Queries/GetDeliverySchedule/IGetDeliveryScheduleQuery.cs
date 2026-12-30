using Deskizr.Application.Shared.Domain;
using Deskizr.Contracts.Tickets;
using LanguageExt;

namespace Deskizr.Application.Tickets.Queries.GetDeliverySchedule;

/// <summary>The delivery's schedule, read when the API starts (roadmap item P-022).</summary>
public interface IGetDeliveryScheduleQuery
{
    Task<Either<Error, DeliveryScheduleDto>> Execute(Contracts.Tickets.GetDeliverySchedule query, CancellationToken cancellationToken);
}
