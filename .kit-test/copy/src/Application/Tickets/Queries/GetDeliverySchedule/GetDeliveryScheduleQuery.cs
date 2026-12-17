using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Contracts.Tickets;
using LanguageExt;
using Microsoft.EntityFrameworkCore;

namespace Deskizr.Application.Tickets.Queries.GetDeliverySchedule;

/// <summary>The delivery's schedule, read when the API starts (roadmap item P-022).</summary>
public interface IGetDeliveryScheduleQuery
{
    Task<Either<Error, DeliveryScheduleDto>> Execute(Contracts.Tickets.GetDeliverySchedule query, CancellationToken cancellationToken);
}

/// <summary>
/// What the original's start reads to start its scheduler (<c>App_Start/Startup.PushNotifications.cs:57-68</c>): on or off, and the delivery
/// interval; the defaults (off, 2 minutes) when no settings are stored.
/// </summary>
public sealed class GetDeliveryScheduleQuery(IReadOnlyDataStore store) : IGetDeliveryScheduleQuery
{
    public async Task<Either<Error, DeliveryScheduleDto>> Execute(Contracts.Tickets.GetDeliverySchedule query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var stored = await store.Query<ApplicationPushNotificationSetting>()
            .SingleOrDefaultAsync(settings => settings.ApplicationName == ApplicationPushNotificationSetting.TicketDesk, cancellationToken);
        var settings = DeliverySettings.From(stored?.SettingsJson);
        return new DeliveryScheduleDto(settings.IsEnabled, settings.DeliveryIntervalMinutes);
    }
}
