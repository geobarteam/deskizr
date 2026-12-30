using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Application.Tickets.Handlers.QueueTicketNotifications;
using Deskizr.Application.Tickets.Queries.GetTicket;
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
        queue.SiteRootUrlAsync(Arg.Any<CancellationToken>()).Returns(string.Empty);
        var tickets = Substitute.For<IGetTicketQuery>();
        tickets.Execute(Arg.Any<GetTicket>(), Arg.Any<CancellationToken>()).Returns(Either<Error, TicketDto>.Right(s_ticket));
        var emails = Substitute.For<ITicketEmailRenderer>();
        emails.RenderAsync(Arg.Any<TicketEmail>(), Arg.Any<CancellationToken>()).Returns(new RenderedTicketEmail("html", "text"));
        var handler = new QueueTicketNotificationsHandler(
            queue, subscribers, Substitute.For<IUnitOfWork>(), clock, tickets, emails, new ServerCultureSetting(System.Globalization.CultureInfo.InvariantCulture));

        (await handler.Handle(new QueueTicketNotifications([70], [], "en-US"), CancellationToken.None)).IsRight.ShouldBeTrue();

        added.Single().PushNotificationItem.MessageContent
            .ShouldBe($$"""{"Subject":"Ticket #7 : Printer jams","TicketId":7,"ForNewTicket":false,"IsMultiProject":{{expected}},"Html":"html","Text":"text"}""");
    }

    /// <summary>
    /// DEV-47 (security review of 2026-12-20, F-1): a title with line breaks is queued with a subject of one line, each break a space, so no
    /// header can be added to the mail through a title.
    /// </summary>
    [Theory]
    [Trait("Item", "P-022")]
    [Trait("Deviation", "DEV-47")]
    [InlineData("Printer\r\njams")]
    [InlineData("Printer\njams")]
    [InlineData("Printer\rjams")]
    [InlineData("Printer\r\n\r\njams")]
    public async Task A_title_with_line_breaks_is_queued_with_a_subject_of_one_line(string title)
    {
        var queue = Substitute.For<INotificationQueueRepository>();
        queue.ProjectCountAsync(Arg.Any<CancellationToken>()).Returns(1);
        queue.EventNotificationsAsync(Arg.Is<IReadOnlyCollection<int>>(ids => ids.Count == 1), Arg.Any<CancellationToken>())
            .Returns([new QueuedEventNotification(7, 70, "user-1", false, title)]);
        queue.EventNotificationsAsync(Arg.Is<IReadOnlyCollection<int>>(ids => ids.Count == 0), Arg.Any<CancellationToken>()).Returns([]);
        queue.ScheduledItemsAsync(7, "user-1", Arg.Any<CancellationToken>()).Returns([]);
        var subscribers = Substitute.For<IGetNotificationSubscriberQuery>();
        subscribers.Execute(Arg.Any<GetNotificationSubscriber>(), Arg.Any<CancellationToken>())
            .Returns(Either<Error, NotificationSubscriberDto>.Right(new NotificationSubscriberDto("user-1", true, [3])));
        var added = new List<TicketPushNotificationItem>();
        queue.Add(Arg.Do<TicketPushNotificationItem>(added.Add));
        queue.SiteRootUrlAsync(Arg.Any<CancellationToken>()).Returns(string.Empty);
        var tickets = Substitute.For<IGetTicketQuery>();
        tickets.Execute(Arg.Any<GetTicket>(), Arg.Any<CancellationToken>()).Returns(Either<Error, TicketDto>.Right(s_ticket));
        var emails = Substitute.For<ITicketEmailRenderer>();
        emails.RenderAsync(Arg.Any<TicketEmail>(), Arg.Any<CancellationToken>()).Returns(new RenderedTicketEmail("html", "text"));
        var handler = new QueueTicketNotificationsHandler(
            queue, subscribers, Substitute.For<IUnitOfWork>(), Substitute.For<IClock>(), tickets, emails, new ServerCultureSetting(System.Globalization.CultureInfo.InvariantCulture));

        await handler.Handle(new QueueTicketNotifications([70], [], "en-US"), CancellationToken.None);

        QueuedMail.FromJson(added.Single().PushNotificationItem.MessageContent)!.Subject.ShouldBe("Ticket #7 : Printer jams");
    }

    /// <summary>
    /// Roadmap item P-022: the new ticket broadcast's mail is rendered as the new ticket's (<c>TicketEventNotificationExtensions.cs:46-56</c>),
    /// in the request's language with the server's formats, under the site root; the queue's work leaves the thread's culture as it found it.
    /// </summary>
    [Fact]
    [Trait("Item", "P-022")]
    public async Task The_broadcast_s_mail_is_rendered_for_a_new_ticket_and_the_culture_is_left_as_it_was()
    {
        var queue = Substitute.For<INotificationQueueRepository>();
        queue.ProjectCountAsync(Arg.Any<CancellationToken>()).Returns(2);
        queue.SiteRootUrlAsync(Arg.Any<CancellationToken>()).Returns("https://help.example.com/");
        queue.EventNotificationsAsync(Arg.Is<IReadOnlyCollection<int>>(ids => ids.Count == 1), Arg.Any<CancellationToken>())
            .Returns([new QueuedEventNotification(7, 70, "user-1", false, "Printer jams")]);
        queue.EventNotificationsAsync(Arg.Is<IReadOnlyCollection<int>>(ids => ids.Count == 0), Arg.Any<CancellationToken>()).Returns([]);
        var subscribers = Substitute.For<IGetNotificationSubscriberQuery>();
        subscribers.Execute(Arg.Any<GetNotificationSubscriber>(), Arg.Any<CancellationToken>())
            .Returns(Either<Error, NotificationSubscriberDto>.Right(new NotificationSubscriberDto("new ticket broadcast", true, [3])));
        var tickets = Substitute.For<IGetTicketQuery>();
        tickets.Execute(Arg.Any<GetTicket>(), Arg.Any<CancellationToken>()).Returns(Either<Error, TicketDto>.Right(s_ticket));
        var rendered = new List<TicketEmail>();
        var emails = Substitute.For<ITicketEmailRenderer>();
        emails.RenderAsync(Arg.Do<TicketEmail>(rendered.Add), Arg.Any<CancellationToken>()).Returns(new RenderedTicketEmail("html", "text"));
        var server = System.Globalization.CultureInfo.GetCultureInfo("fr-BE");
        var handler = new QueueTicketNotificationsHandler(queue, subscribers, Substitute.For<IUnitOfWork>(), Substitute.For<IClock>(), tickets, emails, new ServerCultureSetting(server));
        var before = System.Globalization.CultureInfo.CurrentUICulture;

        await handler.Handle(new QueueTicketNotifications([], [70], "de-DE"), CancellationToken.None);

        var email = rendered.ShouldHaveSingleItem();
        (email.ForNewTicket, email.IsMultiProject, email.SiteRootUrl, email.Language.Name, email.Formats.Name, email.Ticket.Title)
            .ShouldBe((true, true, "https://help.example.com/", "de-DE", "fr-BE", "Printer jams"));
        System.Globalization.CultureInfo.CurrentUICulture.ShouldBe(before);
    }

    private static readonly TicketDto s_ticket = new(
        7, "Printer jams", "Active", "Active", "Default", [], null, "Hardware", "Problem", null, null, null, DateTimeOffset.MinValue, null,
        DateTimeOffset.MinValue, null, DateTimeOffset.MinValue, null, null, null, null, null, string.Empty, [], false, [], [], []);
}
