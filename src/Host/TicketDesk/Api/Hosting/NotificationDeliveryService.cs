using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Handlers.DeliverNotifications;
using Deskizr.Application.Tickets.Queries.GetDeliverySchedule;
using Deskizr.Contracts.Tickets;

namespace Deskizr.Host.TicketDesk.Api.Hosting;

/// <summary>
/// The delivery of the queued notifications (roadmap item P-022, DEV-17, in place of the original's <c>InProcessPushNotificationScheduler</c>):
/// out of demo mode, a round at start and then one every delivery interval, the interval the push notification settings name at start;
/// when they say off at start, no round follows, as the original starts its scheduler only then
/// (<c>App_Start/Startup.PushNotifications.cs:57-68</c>). It runs on the App Service too, where the original left delivery to its WebJob.
/// A round that fails is logged and the next one comes at the next interval (DEV-15).
/// </summary>
public sealed partial class NotificationDeliveryService(
    IServiceScopeFactory scopes, IConfiguration configuration, TimeProvider time, ILogger<NotificationDeliveryService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (configuration.GetValue<bool>("TicketDesk:DemoModeEnabled"))
        {
            return;
        }

        DeliveryScheduleDto schedule;
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            schedule = (await scope.ServiceProvider.GetRequiredService<IGetDeliveryScheduleQuery>().Execute(new GetDeliverySchedule(), stoppingToken))
                .OrThrow("The delivery's schedule could not be read");
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogStartFailed(logger, exception);
            return;
        }

        if (!schedule.IsEnabled)
        {
            return;
        }

        await RoundAsync(stoppingToken);
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(Math.Max(schedule.DeliveryIntervalMinutes, 1)), time);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await RoundAsync(stoppingToken);
        }
    }

    private async Task RoundAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            (await scope.ServiceProvider.GetRequiredService<IDeliverNotificationsHandler>().Handle(new DeliverNotifications(), cancellationToken))
                .OrThrow("The notifications could not be delivered");
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogRoundFailed(logger, exception);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "The notification delivery could not start.")]
    private static partial void LogStartFailed(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Error, Message = "A round of the notification delivery failed.")]
    private static partial void LogRoundFailed(ILogger logger, Exception exception);
}
