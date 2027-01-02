using System.Data.Common;
using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Handlers.EnsurePushNotificationSettings;
using Deskizr.Application.Tickets.Handlers.QueueTicketNotifications;
using Deskizr.Application.Tickets.Infrastructure;
using Deskizr.Application.Users.Handlers.EnsureBroadcastDestinations;
using Deskizr.Contracts.Tickets;
using Microsoft.Extensions.Options;

namespace Deskizr.Host.TicketDesk.Api.Hosting;

/// <summary>
/// The notification queue's background work (roadmap item P-021, DEV-13, in place of the original's <c>QueueBackgroundWorkItem</c> of
/// <c>App_Start/Startup.PushNotifications.cs:38-96</c>). At start, out of demo mode, the push notification settings are read (stored with
/// their defaults when none are); when they say on, the new ticket broadcast's destinations are set, and then the events of each save are
/// taken into the queue, one save after the other. Off, or in demo mode, the events saved are let go, as the original registers no handler
/// then. A failure is logged and the work goes on with the next save, where the original's empty catch goes on silently (DEV-15). When the
/// settings are saved (roadmap item P-023), the next save's events find them read again, as after the original's restart.
/// </summary>
public sealed partial class NotificationQueueService(
    IServiceScopeFactory scopes, SavedEventsChannel queue, NotificationSettingsSignal settingsChanged, IOptions<TicketDeskOptions> options, ILogger<NotificationQueueService> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var demoMode = options.Value.DemoModeEnabled;
        var changed = settingsChanged.Changed;
        var enabled = !demoMode && await StartQueueAsync(stoppingToken);
        while (await queue.Reader.WaitToReadAsync(stoppingToken))
        {
            while (queue.Reader.TryRead(out var saved))
            {
                if (changed.IsCancellationRequested)
                {
                    changed = settingsChanged.Changed;
                    enabled = !demoMode && await StartQueueAsync(stoppingToken);
                }

                if (enabled)
                {
                    await QueueAsync(saved, stoppingToken);
                }
            }
        }
    }

    private async Task<bool> StartQueueAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var settings = (await scope.ServiceProvider.GetRequiredService<IEnsurePushNotificationSettingsHandler>()
                .Handle(new EnsurePushNotificationSettings(), cancellationToken)).OrThrow("The push notification settings could not be read");
            if (!settings.IsEnabled)
            {
                return false;
            }

            await using var broadcastScope = scopes.CreateAsyncScope();
            (await broadcastScope.ServiceProvider.GetRequiredService<IEnsureBroadcastDestinationsHandler>()
                .Handle(new Contracts.Users.EnsureBroadcastDestinations(settings.IsBroadcastEnabled, settings.BroadcastToCustomAddress, settings.CustomAddress, settings.CustomDisplayName), cancellationToken))
                .OrThrow("The new ticket broadcast's destinations could not be set");
            return true;
        }
        catch (Exception exception) when (IsCutOffByStop(exception, cancellationToken))
        {
            return false;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogStartFailed(logger, exception);
            return false;
        }
    }

    private async Task QueueAsync(QueueTicketNotifications saved, CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            (await scope.ServiceProvider.GetRequiredService<IQueueTicketNotificationsHandler>().Handle(saved, cancellationToken))
                .OrThrow("The notifications could not be queued");
        }
        catch (Exception exception) when (IsCutOffByStop(exception, cancellationToken))
        {
            // The stop ends the work at the next wait for a save.
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogFailed(logger, exception);
        }
    }

    /// <summary>
    /// True for a database error once the API's stop was asked for: SQL Server's client answers a command the stop cancels with a database
    /// error in place of a cancellation, and EF Core wraps the one of a save. No failure of the queue, so not logged as one.
    /// </summary>
    private static bool IsCutOffByStop(Exception exception, CancellationToken stoppingToken) =>
        stoppingToken.IsCancellationRequested && exception is DbException or { InnerException: DbException };

    [LoggerMessage(Level = LogLevel.Error, Message = "The notification queue could not start.")]
    private static partial void LogStartFailed(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Error, Message = "The notifications of a save could not be queued.")]
    private static partial void LogFailed(ILogger logger, Exception exception);
}
