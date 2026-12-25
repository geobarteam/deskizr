using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Handlers.DeliverNotifications;
using Deskizr.Application.Tickets.Infrastructure;
using Deskizr.Application.Tickets.Queries.GetDeliverySchedule;
using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Api.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// P-023: the API's hosted service of the delivery, with only its query and handler faked. When the push notification settings are saved,
/// the delivery starts again on them, as the original's restart after the save makes it. Written after the code, for the mutation check (T-2).
/// </summary>
public sealed class TicketDeskNotificationDeliveryServiceTests
{
    [Fact]
    [Trait("Item", "P-023")]
    public async Task Settings_saved_on_start_the_delivery_that_was_off()
    {
        var schedule = Substitute.For<IGetDeliveryScheduleQuery>();
        schedule.Execute(Arg.Any<GetDeliverySchedule>(), Arg.Any<CancellationToken>()).Returns(new DeliveryScheduleDto(false, 1));
        var rounds = new TaskCompletionSource();
        var deliver = Substitute.For<IDeliverNotificationsHandler>();
        deliver.Handle(Arg.Any<DeliverNotifications>(), Arg.Any<CancellationToken>()).Returns(_ =>
        {
            rounds.TrySetResult();
            return new DeliveryRoundDto(true, 1, 0);
        });
        var services = new ServiceCollection().AddSingleton(schedule).AddSingleton(deliver).BuildServiceProvider();
        var configuration = Options.Create(new TicketDeskOptions { DemoModeEnabled = false });
        using var signal = new NotificationSettingsSignal();
        using var service = new NotificationDeliveryService(
            services.GetRequiredService<IServiceScopeFactory>(), signal, configuration, TimeProvider.System, NullLogger<NotificationDeliveryService>.Instance);
        await service.StartAsync(CancellationToken.None);
        await Eventually.UntilAsync(() => schedule.ReceivedCalls().Any(), TimeSpan.FromSeconds(10), TimeSpan.FromMilliseconds(20));

        await Eventually.UntilAsync(() => rounds.Task.IsCompleted || schedule.ReceivedCalls().Count() > 1, TimeSpan.FromMilliseconds(200), TimeSpan.FromMilliseconds(20)); // a round or a read more, if one comes
        rounds.Task.IsCompleted.ShouldBeFalse();
        schedule.ReceivedCalls().Count().ShouldBe(1); // off, it waits for the next change: it does not read the schedule again and again
        schedule.Execute(Arg.Any<GetDeliverySchedule>(), Arg.Any<CancellationToken>()).Returns(new DeliveryScheduleDto(true, 1));
        signal.Raise();

        await rounds.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await Eventually.UntilAsync(() => deliver.ReceivedCalls().Count() > 1 || schedule.ReceivedCalls().Count() > 2, TimeSpan.FromMilliseconds(300), TimeSpan.FromMilliseconds(20)); // a round or a read more, if one comes
        deliver.ReceivedCalls().Count().ShouldBe(1); // the next round waits for the interval, a minute
        schedule.ReceivedCalls().Count().ShouldBe(2);
        await service.StopAsync(CancellationToken.None);
    }

    /// <summary>A schedule that cannot be read is logged once and waits for the next change of the settings, which starts the delivery.</summary>
    [Fact]
    [Trait("Item", "P-023")]
    public async Task A_schedule_that_cannot_be_read_waits_for_the_next_change()
    {
        var schedule = Substitute.For<IGetDeliveryScheduleQuery>();
        schedule.Execute(Arg.Any<GetDeliverySchedule>(), Arg.Any<CancellationToken>()).Returns(Error.Invalid("The database is gone."));
        var (deliver, rounds) = Deliver();
        using var signal = new NotificationSettingsSignal();
        using var service = Service(schedule, deliver, signal, TimeProvider.System);
        await service.StartAsync(CancellationToken.None);
        await CallsAsync(schedule, 1);

        await Eventually.UntilAsync(() => schedule.ReceivedCalls().Count() > 1, TimeSpan.FromMilliseconds(200), TimeSpan.FromMilliseconds(20)); // a read more, if one comes
        schedule.ReceivedCalls().Count().ShouldBe(1);
        schedule.Execute(Arg.Any<GetDeliverySchedule>(), Arg.Any<CancellationToken>()).Returns(new DeliveryScheduleDto(true, 1));
        signal.Raise();

        await rounds.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await service.StopAsync(CancellationToken.None);
    }

    /// <summary>On, each delivery interval brings one round on the schedule read at the start, until the settings change.</summary>
    [Fact]
    [Trait("Item", "P-023")]
    public async Task Each_interval_brings_one_round_on_the_schedule_read_once()
    {
        var schedule = Substitute.For<IGetDeliveryScheduleQuery>();
        schedule.Execute(Arg.Any<GetDeliverySchedule>(), Arg.Any<CancellationToken>()).Returns(new DeliveryScheduleDto(true, 1));
        var (deliver, _) = Deliver();
        var time = new FakeTimeProvider();
        using var signal = new NotificationSettingsSignal();
        using var service = Service(schedule, deliver, signal, time);
        await service.StartAsync(CancellationToken.None);
        await CallsAsync(deliver, 1);

        time.Advance(TimeSpan.FromMinutes(1));
        await CallsAsync(deliver, 2);
        time.Advance(TimeSpan.FromMinutes(1));
        await CallsAsync(deliver, 3);

        schedule.ReceivedCalls().Count().ShouldBe(1);
        await service.StopAsync(CancellationToken.None);
    }

    private static (IDeliverNotificationsHandler Deliver, TaskCompletionSource Rounds) Deliver()
    {
        var rounds = new TaskCompletionSource();
        var deliver = Substitute.For<IDeliverNotificationsHandler>();
        deliver.Handle(Arg.Any<DeliverNotifications>(), Arg.Any<CancellationToken>()).Returns(_ =>
        {
            rounds.TrySetResult();
            return new DeliveryRoundDto(true, 1, 0);
        });
        return (deliver, rounds);
    }

    private static NotificationDeliveryService Service(IGetDeliveryScheduleQuery schedule, IDeliverNotificationsHandler deliver, NotificationSettingsSignal signal, TimeProvider time)
    {
        var services = new ServiceCollection().AddSingleton(schedule).AddSingleton(deliver).BuildServiceProvider();
        var configuration = Options.Create(new TicketDeskOptions { DemoModeEnabled = false });
        return new NotificationDeliveryService(services.GetRequiredService<IServiceScopeFactory>(), signal, configuration, time, NullLogger<NotificationDeliveryService>.Instance);
    }

    /// <summary>Waits until the fake received the count of calls, for 10 seconds at most, and then for none more.</summary>
    private static async Task CallsAsync(object fake, int count)
    {
        await Eventually.UntilAsync(() => fake.ReceivedCalls().Count() >= count, TimeSpan.FromSeconds(10), TimeSpan.FromMilliseconds(20));
        await Eventually.UntilAsync(() => fake.ReceivedCalls().Count() > count, TimeSpan.FromMilliseconds(100), TimeSpan.FromMilliseconds(20)); // a call more, if one comes
        fake.ReceivedCalls().Count().ShouldBe(count);
    }
}
