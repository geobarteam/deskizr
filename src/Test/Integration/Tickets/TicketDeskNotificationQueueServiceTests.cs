using System.Data.Common;
using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Handlers.EnsurePushNotificationSettings;
using Deskizr.Application.Tickets.Handlers.QueueTicketNotifications;
using Deskizr.Application.Tickets.Infrastructure;
using Deskizr.Application.Users.Handlers.EnsureBroadcastDestinations;
using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Api.Hosting;
using LanguageExt;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// P-021, DEV-15: the API's hosted service of the notification queue, with only its handlers and its log faked. A failure is logged and
/// the work goes on with the next save, where the original's empty catch goes on silently. Written after the code, for the mutation check (T-2).
/// </summary>
public sealed class TicketDeskNotificationQueueServiceTests
{
    private static readonly PushNotificationSettingsDto s_on = new(true, true, false, null, null);

    [Fact]
    [Trait("Item", "P-021")]
    public async Task A_failed_save_is_logged_and_the_next_one_is_still_queued()
    {
        var (handlers, queued) = Handlers(s_on);
        handlers.Queue.Handle(Arg.Is<QueueTicketNotifications>(command => command.EventIds[0] == 1), Arg.Any<CancellationToken>())
            .Returns(Error.Invalid("The database is gone."));
        var logger = new RecordingLogger();
        var channel = new SavedEventsChannel();
        using var service = Service(handlers, channel, logger, demoMode: false);

        await service.StartAsync(CancellationToken.None);
        channel.Add(new QueueTicketNotifications([1], [], "en-US"));
        channel.Add(new QueueTicketNotifications([2], [], "en-US"));

        (await queued.Task.WaitAsync(TimeSpan.FromSeconds(10))).ShouldBe([2]);
        logger.Entries.ShouldBe([(LogLevel.Error, "The notifications of a save could not be queued.", "The notifications could not be queued: The database is gone.")]);
        await handlers.Broadcast.Received(1).Handle(new Contracts.Users.EnsureBroadcastDestinations(true, false, null, null), Arg.Any<CancellationToken>());
        await service.StopAsync(CancellationToken.None);
    }

    [Theory]
    [Trait("Item", "P-021")]
    [InlineData(false, false, false, false, "")]
    [InlineData(true, true, true, false, "")]
    [InlineData(true, false, false, true, "The notification queue could not start. The push notification settings could not be read: No settings.")]
    [InlineData(true, false, true, false, "The notification queue could not start. The new ticket broadcast's destinations could not be set: No staff.")]
    public async Task Off_in_demo_mode_or_after_a_failed_start_nothing_is_queued(bool enabled, bool demoMode, bool broadcastFails, bool settingsFail, string logged)
    {
        var (handlers, _) = Handlers(s_on with { IsEnabled = enabled });
        if (settingsFail)
        {
            handlers.Settings.Handle(Arg.Any<EnsurePushNotificationSettings>(), Arg.Any<CancellationToken>())
                .Returns(Error.Invalid("No settings."));
        }

        if (broadcastFails)
        {
            handlers.Broadcast.Handle(Arg.Any<Contracts.Users.EnsureBroadcastDestinations>(), Arg.Any<CancellationToken>()).Returns(Error.Invalid("No staff."));
        }

        var logger = new RecordingLogger();
        var channel = new SavedEventsChannel();
        using var service = Service(handlers, channel, logger, demoMode);

        await service.StartAsync(CancellationToken.None);
        channel.Add(new QueueTicketNotifications([1], [], "en-US"));
        // what is logged, or a queueing that should not come; with nothing to log, half a second for a queueing, if one comes
        await Eventually.UntilAsync(
            () => handlers.Queue.ReceivedCalls().Any() || (logged.Length > 0 && string.Join(';', logger.Entries.Select(entry => $"{entry.Message} {entry.Exception}".Trim())) == logged),
            logged.Length > 0 ? TimeSpan.FromSeconds(10) : TimeSpan.FromMilliseconds(500),
            TimeSpan.FromMilliseconds(20));

        await handlers.Queue.DidNotReceive().Handle(Arg.Any<QueueTicketNotifications>(), Arg.Any<CancellationToken>());
        string.Join(';', logger.Entries.Select(entry => $"{entry.Message} {entry.Exception}".Trim())).ShouldBe(logged);
        await service.StopAsync(CancellationToken.None);
    }

    /// <summary>P-023: settings saved on while the queue was off are read again before the next save's events, as after the original's restart.</summary>
    [Fact]
    [Trait("Item", "P-023")]
    public async Task Settings_saved_on_are_read_again_before_the_next_save()
    {
        var (handlers, queued) = Handlers(s_on with { IsEnabled = false });
        var channel = new SavedEventsChannel();
        using var signal = new NotificationSettingsSignal();
        using var service = Service(handlers, channel, new RecordingLogger(), demoMode: false, signal);
        await service.StartAsync(CancellationToken.None);
        await Eventually.UntilAsync(() => handlers.Settings.ReceivedCalls().Any(), TimeSpan.FromSeconds(10), TimeSpan.FromMilliseconds(20));

        handlers.Settings.Handle(Arg.Any<EnsurePushNotificationSettings>(), Arg.Any<CancellationToken>()).Returns(s_on);
        signal.Raise();
        channel.Add(new QueueTicketNotifications([3], [], "en-US"));

        (await queued.Task.WaitAsync(TimeSpan.FromSeconds(10))).ShouldBe([3]);
        await handlers.Broadcast.Received(1).Handle(new Contracts.Users.EnsureBroadcastDestinations(true, false, null, null), Arg.Any<CancellationToken>());
        await service.StopAsync(CancellationToken.None);
    }

    /// <summary>A database error without a stop is a real failure to start: logged as an error, and the service goes on without its queue.</summary>
    [Fact]
    [Trait("Item", "P-021")]
    public async Task A_database_error_at_the_start_without_a_stop_is_logged()
    {
        var (handlers, _) = Handlers(s_on);
        handlers.Settings.Handle(Arg.Any<EnsurePushNotificationSettings>(), Arg.Any<CancellationToken>()).ThrowsAsync(new DatabaseError("The database is gone."));
        var logger = new RecordingLogger();
        using var service = Service(handlers, new SavedEventsChannel(), logger, demoMode: false);

        await service.StartAsync(CancellationToken.None);
        await Eventually.UntilAsync(() => logger.Entries.Count > 0, TimeSpan.FromSeconds(10), TimeSpan.FromMilliseconds(20));

        logger.Entries.ShouldBe([(LogLevel.Error, "The notification queue could not start.", "The database is gone.")]);
        service.ExecuteTask!.IsCompleted.ShouldBeFalse();
        await service.StopAsync(CancellationToken.None);
    }

    /// <summary>The events of a save cut off by the stop: the database error the cancelled command answers with is no failure of the queue.</summary>
    [Fact]
    [Trait("Item", "P-021")]
    public async Task A_save_cut_off_by_the_stop_is_not_logged_as_an_error()
    {
        var (handlers, _) = Handlers(s_on);
        var begun = new TaskCompletionSource();
        handlers.Queue.Handle(Arg.Any<QueueTicketNotifications>(), Arg.Any<CancellationToken>()).Returns(call =>
        {
            var cutOff = new TaskCompletionSource<Either<Error, Unit>>();
            call.Arg<CancellationToken>().Register(() => cutOff.SetException(new DatabaseError("Operation cancelled by user.")));
            begun.SetResult();
            return cutOff.Task;
        });
        var logger = new RecordingLogger();
        var channel = new SavedEventsChannel();
        using var service = Service(handlers, channel, logger, demoMode: false);
        await service.StartAsync(CancellationToken.None);
        channel.Add(new QueueTicketNotifications([1], [], "en-US"));
        await begun.Task.WaitAsync(TimeSpan.FromSeconds(10));

        await service.StopAsync(CancellationToken.None);

        logger.Entries.ShouldBeEmpty();
    }

    private static (FakeHandlers Handlers, TaskCompletionSource<int[]> Queued) Handlers(PushNotificationSettingsDto settings)
    {
        var handlers = new FakeHandlers(
            Substitute.For<IEnsurePushNotificationSettingsHandler>(), Substitute.For<IEnsureBroadcastDestinationsHandler>(), Substitute.For<IQueueTicketNotificationsHandler>());
        handlers.Settings.Handle(Arg.Any<EnsurePushNotificationSettings>(), Arg.Any<CancellationToken>()).Returns(settings);
        handlers.Broadcast.Handle(Arg.Any<Contracts.Users.EnsureBroadcastDestinations>(), Arg.Any<CancellationToken>()).Returns(Unit.Default);
        var queued = new TaskCompletionSource<int[]>();
        handlers.Queue.Handle(Arg.Any<QueueTicketNotifications>(), Arg.Any<CancellationToken>()).Returns(call =>
        {
            queued.TrySetResult(call.Arg<QueueTicketNotifications>().EventIds);
            return Unit.Default;
        });
        return (handlers, queued);
    }

    private static NotificationQueueService Service(FakeHandlers handlers, SavedEventsChannel channel, RecordingLogger logger, bool demoMode, NotificationSettingsSignal? signal = null)
    {
        var services = new ServiceCollection().AddSingleton(handlers.Settings).AddSingleton(handlers.Broadcast).AddSingleton(handlers.Queue).BuildServiceProvider();
        var configuration = Options.Create(new TicketDeskOptions { DemoModeEnabled = demoMode });
        return new NotificationQueueService(services.GetRequiredService<IServiceScopeFactory>(), channel, signal ?? s_unchanged, configuration, logger);
    }

    /// <summary>A signal no test raises.</summary>
    private static readonly NotificationSettingsSignal s_unchanged = new();

    private sealed record FakeHandlers(IEnsurePushNotificationSettingsHandler Settings, IEnsureBroadcastDestinationsHandler Broadcast, IQueueTicketNotificationsHandler Queue);

    /// <summary>A database error, as SQL Server's client throws one.</summary>
    private sealed class DatabaseError(string message) : DbException(message);

    /// <summary>The log: it keeps each entry's level, message and exception's message.</summary>
    private sealed class RecordingLogger : ILogger<NotificationQueueService>
    {
        public List<(LogLevel Level, string Message, string? Exception)> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Entries.Add((logLevel, formatter(state, exception), exception?.Message));
    }
}
