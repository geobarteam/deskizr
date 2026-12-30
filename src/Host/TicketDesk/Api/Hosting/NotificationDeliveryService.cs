using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Handlers.DeliverNotifications;
using Deskizr.Application.Tickets.Infrastructure;
using Deskizr.Application.Tickets.Queries.GetDeliverySchedule;
using Deskizr.Contracts.Tickets;
using Microsoft.Extensions.Options;

namespace Deskizr.Host.TicketDesk.Api.Hosting;

/// <summary>
/// The delivery of the queued notifications (roadmap item P-022, DEV-17, in place of the original's <c>InProcessPushNotificationScheduler</c>):
/// out of demo mode, a round at start and then one every delivery interval, the interval the push notification settings name at start;
/// when they say off at start, no round follows, as the original starts its scheduler only then
/// (<c>App_Start/Startup.PushNotifications.cs:57-68</c>). It runs on the App Service too, where the original left delivery to its WebJob.
/// A round that fails is logged and the next one comes at the next interval (DEV-15). When the settings are saved (roadmap item P-023), the
/// delivery starts again on them, as after the original's restart.
/// </summary>
public sealed partial class NotificationDeliveryService(
    IServiceScopeFactory scopes, NotificationSettingsSignal settingsChanged, IOptions<TicketDeskOptions> options, TimeProvider time, ILogger<NotificationDeliveryService> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (options.Value.DemoModeEnabled)
        {
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            var changed = settingsChanged.Changed;
            using var until = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken, changed);
            try
            {
                await DeliverAsync(stoppingToken, until.Token);
            }
            catch (OperationCanceledException) when (changed.IsCancellationRequested && !stoppingToken.IsCancellationRequested)
            {
                // The settings changed: the delivery starts again on them.
            }
        }
    }

    /// <summary>The delivery on the settings as they stand: a round at once and then every interval, or nothing while they say off, until <paramref name="until"/>.</summary>
    private async Task DeliverAsync(CancellationToken stoppingToken, CancellationToken until)
    {
        DeliveryScheduleDto schedule;
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            schedule = (await scope.ServiceProvider.GetRequiredService<IGetDeliveryScheduleQuery>().Execute(new GetDeliverySchedule(), stoppingToken))
                .OrThrow("The delivery's schedule could not be read");
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // The exception's type only: its message may name a recipient (security review of 2026-12-20, F-13).
            LogStartFailed(logger, exception.GetType().Name);
            await Task.Delay(Timeout.Infinite, until);
            return;
        }

        if (!schedule.IsEnabled)
        {
            await Task.Delay(Timeout.Infinite, until);
            return;
        }

        await RoundAsync(stoppingToken);
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(Math.Max(schedule.DeliveryIntervalMinutes, 1)), time);
        while (await timer.WaitForNextTickAsync(until))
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
            // The exception's type only: its message may name a recipient (security review of 2026-12-20, F-13).
            LogRoundFailed(logger, exception.GetType().Name);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "The notification delivery could not start with {ExceptionType}.")]
    private static partial void LogStartFailed(ILogger logger, string exceptionType);

    [LoggerMessage(Level = LogLevel.Error, Message = "A round of the notification delivery failed with {ExceptionType}.")]
    private static partial void LogRoundFailed(ILogger logger, string exceptionType);
}
