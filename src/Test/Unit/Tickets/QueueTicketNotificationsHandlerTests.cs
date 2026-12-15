using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Application.Tickets.Handlers.QueueTicketNotifications;
using Deskizr.Application.Users.Queries.GetNotificationSubscriber;
using Deskizr.Contracts.Tickets;
using Deskizr.Contracts.Users;
using LanguageExt;
using NSubstitute;
using Shouldly;

namespace Deskizr.Test.Unit.Tickets;

/// <summary>
/// Roadmap item P-021: the queued mail's "more than one project" flag, as the original sets it (<c>Startup.PushNotifications.cs:190</c>,
/// <c>domainContext.Projects.Count() > 1</c>): off with a single project, on with two. The demo data always has two projects. Written after
/// the code, for a mutation survivor (T-2).
/// </summary>
public sealed class QueueTicketNotificationsHandlerTests
{
    [Theory]
    [Trait("Item", "P-021")]
    [InlineData(1, "false")]
    [InlineData(2, "true")]
    public async Task The_queued_mail_says_more_than_one_project_only_when_there_are_more_than_one(int projects, string expected)
    {
        var queue = Substitute.For<INotificationQueueRepository>();
        queue.ProjectCountAsync(Arg.Any<CancellationToken>()).Returns(projects);
        queue.EventNotificationsAsync(Arg.Is<IReadOnlyCollection<int>>(ids => ids.Count == 1), Arg.Any<CancellationToken>())
            .Returns([new QueuedEventNotification(7, 70, "user-1", false, "Printer jams")]);
        queue.EventNotificationsAsync(Arg.Is<IReadOnlyCollection<int>>(ids => ids.Count == 0), Arg.Any<CancellationToken>()).Returns([]);
        queue.ScheduledItemsAsync(7, "user-1", Arg.Any<CancellationToken>()).Returns([]);
        var subscribers = Substitute.For<IGetNotificationSubscriberQuery>();
        subscribers.Execute(Arg.Any<GetNotificationSubscriber>(), Arg.Any<CancellationToken>())
            .Returns(Either<Error, NotificationSubscriberDto>.Right(new NotificationSubscriberDto("user-1", true, [3])));
        var clock = Substitute.For<IClock>();
        clock.Now.Returns(new DateTimeOffset(2026, 3, 2, 10, 0, 0, TimeSpan.Zero));
        var added = new List<TicketPushNotificationItem>();
        queue.Add(Arg.Do<TicketPushNotificationItem>(added.Add));
        var handler = new QueueTicketNotificationsHandler(queue, subscribers, Substitute.For<IUnitOfWork>(), clock);

        (await handler.Handle(new QueueTicketNotifications([70], [], "en-US"), CancellationToken.None)).IsRight.ShouldBeTrue();

        added.Single().PushNotificationItem.MessageContent
            .ShouldBe($$"""{"Subject":"Ticket #7 : Printer jams","TicketId":7,"ForNewTicket":false,"IsMultiProject":{{expected}}}""");
    }
}
