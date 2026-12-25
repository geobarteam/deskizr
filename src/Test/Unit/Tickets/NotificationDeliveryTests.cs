using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Application.Tickets.Handlers.DeliverNotifications;
using Deskizr.Application.Users.Queries.GetNotificationDestination;
using Deskizr.Contracts.Tickets;
using Deskizr.Contracts.Users;
using LanguageExt;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;

namespace Deskizr.Test.Unit.Tickets;

/// <summary>
/// Roadmap item P-022: the delivery's rules, each with its expected value from the original's code: the outcome of an attempt
/// (<c>PushNotificationDeliveryProviderBase.cs:30-67</c>), the provider of a destination (<c>PushNotificationDeliveryManager.cs:142-153</c>),
/// the settings' defaults (<c>ApplicationPushNotificationSetting.cs:29-41</c>, <c>SmtpDeliveryProviderConfiguration.cs:22-29</c>) and the
/// round (<c>PushNotificationDeliveryManager.cs:99-140</c>, <c>InProcessPushNotificationScheduler.cs:32-46</c>).
/// </summary>
public sealed class NotificationDeliveryTests
{
    private static readonly DateTimeOffset s_due = new(2026, 3, 2, 10, 0, 0, TimeSpan.Zero);

    /// <summary>
    /// An attempt's outcome: sent clears the send date; a failure retries with the date moved by the interval XOR the count, counting a
    /// retry only when the item was already retrying; past the maximum it fails with no date.
    /// </summary>
    [Theory]
    [Trait("Item", "P-022")]
    [InlineData(PushNotificationItemStatus.Scheduled, 0, true, PushNotificationItemStatus.Sent, 0, null)]
    [InlineData(PushNotificationItemStatus.Retrying, 2, true, PushNotificationItemStatus.Sent, 3, null)]
    [InlineData(PushNotificationItemStatus.Scheduled, 0, false, PushNotificationItemStatus.Retrying, 0, 2)]
    [InlineData(PushNotificationItemStatus.Retrying, 0, false, PushNotificationItemStatus.Retrying, 1, 3)]
    [InlineData(PushNotificationItemStatus.Retrying, 1, false, PushNotificationItemStatus.Retrying, 2, 0)]
    [InlineData(PushNotificationItemStatus.Retrying, 4, false, PushNotificationItemStatus.Retrying, 5, 7)]
    [InlineData(PushNotificationItemStatus.Retrying, 5, false, PushNotificationItemStatus.Failed, 6, null)]
    public void An_attempt_settles_the_item_as_the_original_does(
        PushNotificationItemStatus status, int retries, bool sent, PushNotificationItemStatus expectedStatus, int expectedRetries, int? expectedMinutesLater)
    {
        var item = Item(status, retries);

        NotificationDeliveryRules.Apply(item, sent, retryAttempts: 5, retryIntervalMinutes: 2);

        item.DeliveryStatus.ShouldBe(expectedStatus);
        item.RetryCount.ShouldBe(expectedRetries);
        item.ScheduledSendDate.ShouldBe(expectedMinutesLater is { } minutes ? s_due.AddMinutes(minutes) : null);
    }

    [Fact]
    [Trait("Item", "P-022")]
    public void A_destination_without_a_provider_is_not_available_with_no_send_date()
    {
        var item = Item(PushNotificationItemStatus.Scheduled, 0);

        NotificationDeliveryRules.NotAvailable(item);

        item.DeliveryStatus.ShouldBe(PushNotificationItemStatus.NotAvailable);
        item.ScheduledSendDate.ShouldBeNull();
    }

    /// <summary>The first enabled provider sends e-mail; another destination type has none; an unknown enabled provider fails the round.</summary>
    [Theory]
    [Trait("Item", "P-022")]
    [InlineData("""[{"ProviderAssemblyQualifiedName":"TicketDesk.PushNotifications.Delivery.SmtpDeliveryProvider, TicketDesk.PushNotifications","IsEnabled":false},{"ProviderAssemblyQualifiedName":"TicketDesk.PushNotifications.Delivery.SendGridDeliveryProvider, TicketDesk.PushNotifications","IsEnabled":true}]""", "email", "SendGrid")]
    [InlineData("""[{"ProviderAssemblyQualifiedName":"TicketDesk.PushNotifications.Delivery.SmtpDeliveryProvider, TicketDesk.PushNotifications, Version=1.0.0.0","IsEnabled":true}]""", "email", "Smtp")]
    [InlineData("""[{"ProviderAssemblyQualifiedName":"TicketDesk.PushNotifications.Delivery.SmtpDeliveryProvider, TicketDesk.PushNotifications","IsEnabled":true}]""", "sms", "none")]
    [InlineData("""[]""", "email", "none")]
    [InlineData("""[{"ProviderAssemblyQualifiedName":"Other.Provider, Other","IsEnabled":true}]""", "email", "fails")]
    [InlineData("""[{"ProviderAssemblyQualifiedName":"Other.Provider, Other","IsEnabled":false},{"ProviderAssemblyQualifiedName":"TicketDesk.PushNotifications.Delivery.SmtpDeliveryProvider, TicketDesk.PushNotifications","IsEnabled":true}]""", "email", "Smtp")]
    public void A_destination_gets_the_first_enabled_provider(string providers, string destinationType, string expected)
    {
        var settings = DeliverySettings.From($$"""{"IsEnabled":true,"DeliveryProviderSettings":{{providers}}}""");

        var outcome = expected == "fails"
            ? Should.Throw<InvalidOperationException>(() => NotificationDeliveryRules.ProviderFor(settings, destinationType)).GetType().Name
            : NotificationDeliveryRules.ProviderFor(settings, destinationType)?.Kind?.ToString() ?? "none";

        outcome.ShouldBe(expected == "fails" ? nameof(InvalidOperationException) : expected);
    }

    [Fact]
    [Trait("Item", "P-022")]
    public void Settings_without_values_take_the_original_s_defaults()
    {
        DeliverySettings.From(null).ShouldBe(new DeliverySettings(false, 2, 5, 2, []), new DeliverySettingsComparer());
        DeliverySettings.From("""{"IsEnabled":true,"DeliveryIntervalMinutes":7,"RetryAttempts":1,"RetryIntervalMinutes":3,"DeliveryProviderSettings":[]}""")
            .ShouldBe(new DeliverySettings(true, 7, 1, 3, []), new DeliverySettingsComparer());
    }

    [Fact]
    [Trait("Item", "P-022")]
    public void The_smtp_configuration_takes_the_original_s_defaults_and_keeps_what_is_stored()
    {
        Provider("""{}""").Smtp().ShouldBe(new SmtpConfiguration("localhost", 25, false, null, null, null, "TicketDesk"));
        Provider("""{"SmtpServer":"mail.example.com","SmtpPort":2525,"EnableSsl":true,"SmtpUserName":"desk","SmtpPassword":"p","SmtpFromAddress":"a@example.com","SmtpFromDisplayName":null}""").Smtp()
            .ShouldBe(new SmtpConfiguration("mail.example.com", 2525, true, "desk", "p", "a@example.com", null));
        Provider("""{"ApiKey":"k","FromAddress":"a@example.com","FromDisplayName":"Desk","EnableClickTracking":true,"EnableOpenTracking":false}""").SendGrid()
            .ShouldBe(new SendGridConfiguration("k", "a@example.com", "Desk", true, false));
        new DeliveryProviderSetting(DeliveryProviderKind.Smtp, true, null).Smtp().ShouldBe(new SmtpConfiguration("localhost", 25, false, null, null, null, "TicketDesk"));
    }

    /// <summary>The round: off sends nothing; each due item sent and saved before the next; a destination without a provider is not available.</summary>
    [Fact]
    [Trait("Item", "P-022")]
    public async Task A_round_sends_each_due_item_and_saves_it_before_the_next()
    {
        var first = Item(PushNotificationItemStatus.Scheduled, 0, destination: 1);
        var second = Item(PushNotificationItemStatus.Scheduled, 0, destination: 2);
        var (handler, queue, gateway, unitOfWork) = Handler(EnabledSmtp, first, second);
        gateway.SendAsync(Arg.Any<int>(), Arg.Any<DeliveryProviderSetting>(), Arg.Any<QueuedMail>(), Arg.Any<DeliveryDestination>(), Arg.Any<CancellationToken>()).Returns(true);

        var round = (await handler.Handle(new DeliverNotifications(), CancellationToken.None)).IfLeft(_ => throw new InvalidOperationException());

        round.ShouldBe(new DeliveryRoundDto(true, 1, 2));
        first.DeliveryStatus.ShouldBe(PushNotificationItemStatus.Sent);
        second.DeliveryStatus.ShouldBe(PushNotificationItemStatus.NotAvailable);
        await unitOfWork.Received(2).SaveAsync(Arg.Any<CancellationToken>());
        await gateway.Received(1).SendAsync(
            Arg.Any<int>(), Arg.Is<DeliveryProviderSetting>(provider => provider.Kind == DeliveryProviderKind.Smtp), Arg.Is<QueuedMail>(mail => mail.Subject == "Ticket #7 : Printer jams"),
            Arg.Is<DeliveryDestination>(found => found.DestinationAddress == "admin@example.com"), Arg.Any<CancellationToken>());
        await queue.Received(3).NextDueAsync(s_due, Arg.Any<CancellationToken>());
    }

    [Fact]
    [Trait("Item", "P-022")]
    public async Task A_round_with_notifications_off_sends_nothing()
    {
        var (handler, queue, _, _) = Handler("""{"IsEnabled":false,"DeliveryIntervalMinutes":4}""", Item(PushNotificationItemStatus.Scheduled, 0));

        (await handler.Handle(new DeliverNotifications(), CancellationToken.None)).IfLeft(_ => throw new InvalidOperationException())
            .ShouldBe(new DeliveryRoundDto(false, 4, 0));
        await queue.DidNotReceive().NextDueAsync(Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>());
    }

    /// <summary>
    /// The real gateway answers every failure of a send as not sent (DEV-47) and lets only the round's cancellation through: a cancelled
    /// round ends with nothing of the item saved.
    /// </summary>
    [Fact]
    [Trait("Item", "P-022")]
    public async Task A_cancelled_send_ends_the_round_with_the_item_left_as_it_was()
    {
        var item = Item(PushNotificationItemStatus.Scheduled, 0);
        var (handler, _, gateway, unitOfWork) = Handler(EnabledSmtp, item);
        using var stopping = new CancellationTokenSource();
        await stopping.CancelAsync();
        gateway.SendAsync(Arg.Any<int>(), Arg.Any<DeliveryProviderSetting>(), Arg.Any<QueuedMail>(), Arg.Any<DeliveryDestination>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new OperationCanceledException(stopping.Token));

        await Should.ThrowAsync<OperationCanceledException>(() => handler.Handle(new DeliverNotifications(), CancellationToken.None));

        item.DeliveryStatus.ShouldBe(PushNotificationItemStatus.Scheduled);
        await unitOfWork.DidNotReceive().SaveAsync(Arg.Any<CancellationToken>());
    }

    /// <summary>A message that is no queued mail (the original's serialized mail) is not sent: the attempt counts as failed.</summary>
    [Fact]
    [Trait("Item", "P-022")]
    public async Task A_message_that_is_no_queued_mail_is_a_failed_attempt()
    {
        var item = Item(PushNotificationItemStatus.Scheduled, 0);
        item.MessageContent = "AAEAAAD/////AQAAAAAAAAAMAgAAAE";
        var (handler, _, gateway, _) = Handler(EnabledSmtp, item);

        await handler.Handle(new DeliverNotifications(), CancellationToken.None);

        item.DeliveryStatus.ShouldBe(PushNotificationItemStatus.Retrying);
        await gateway.DidNotReceiveWithAnyArgs().SendAsync(default, default!, default!, default!, default);
    }

    [Theory]
    [Trait("Item", "P-022")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not json")]
    public void A_message_that_is_empty_or_no_json_is_no_queued_mail(string? message) => QueuedMail.FromJson(message).ShouldBeNull();

    /// <summary>The links' root: the client setting <c>DefaultSiteRootUrl</c>, empty without one (<c>ClientSettingExtensions.cs:12-15</c>).</summary>
    [Theory]
    [Trait("Item", "P-022")]
    [InlineData("""{"Settings":{"DefaultSiteRootUrl":"https://help.example.com/"}}""", "https://help.example.com/")]
    [InlineData("""{"Settings":{}}""", "")]
    [InlineData(null, "")]
    public void The_site_root_comes_from_the_client_settings(string? clientSettings, string expected) =>
        new ApplicationSetting { ApplicationName = ApplicationSetting.TicketDesk, ClientSettingsJson = clientSettings }.DefaultSiteRootUrl().ShouldBe(expected);

    private const string EnabledSmtp =
        """{"IsEnabled":true,"DeliveryIntervalMinutes":1,"DeliveryProviderSettings":[{"ProviderAssemblyQualifiedName":"TicketDesk.PushNotifications.Delivery.SmtpDeliveryProvider, TicketDesk.PushNotifications","IsEnabled":true,"ProviderConfigurationData":{}}]}""";

    private static (DeliverNotificationsHandler Handler, INotificationQueueRepository Queue, INotificationDeliveryGateway Gateway, IUnitOfWork UnitOfWork) Handler(
        string settingsJson, params PushNotificationItem[] due)
    {
        var queue = Substitute.For<INotificationQueueRepository>();
        queue.SettingsAsync(Arg.Any<CancellationToken>()).Returns(new ApplicationPushNotificationSetting { ApplicationName = "TicketDesk", SettingsJson = settingsJson });
        var pending = new Queue<PushNotificationItem>(due);
        queue.NextDueAsync(Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>()).Returns(_ => pending.TryDequeue(out var next) ? next : null);
        var destinations = Substitute.For<IGetNotificationDestinationQuery>();
        destinations.Execute(Arg.Is<GetNotificationDestination>(query => query.DestinationId == 1), Arg.Any<CancellationToken>())
            .Returns(Either<Error, NotificationDestinationDto>.Right(new NotificationDestinationDto(1, "email", "admin@example.com", "Admin User")));
        destinations.Execute(Arg.Is<GetNotificationDestination>(query => query.DestinationId == 2), Arg.Any<CancellationToken>())
            .Returns(Either<Error, NotificationDestinationDto>.Right(new NotificationDestinationDto(2, "sms", "555", "Admin User")));
        var gateway = Substitute.For<INotificationDeliveryGateway>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var clock = Substitute.For<IClock>();
        clock.Now.Returns(s_due);
        return (new DeliverNotificationsHandler(queue, destinations, gateway, unitOfWork, clock), queue, gateway, unitOfWork);
    }

    private static PushNotificationItem Item(PushNotificationItemStatus status, int retries, int destination = 1) => new()
    {
        ContentSourceId = 7,
        ContentSourceType = PushNotificationItem.TicketSource,
        SubscriberId = "user-1",
        DestinationId = destination,
        DeliveryStatus = status,
        RetryCount = retries,
        CreatedDate = s_due,
        ScheduledSendDate = s_due,
        MessageContent = new QueuedMail("Ticket #7 : Printer jams", 7, false, true, "<p>html</p>", "text").ToJson(),
    };

    private static DeliveryProviderSetting Provider(string configuration) =>
        new(DeliveryProviderKind.Smtp, true, System.Text.Json.Nodes.JsonNode.Parse(configuration)!.AsObject());

    /// <summary>Settings compared by value, their providers by count.</summary>
    private sealed class DeliverySettingsComparer : IEqualityComparer<DeliverySettings>
    {
        public bool Equals(DeliverySettings? x, DeliverySettings? y) =>
            x is not null && y is not null
            && (x.IsEnabled, x.DeliveryIntervalMinutes, x.RetryAttempts, x.RetryIntervalMinutes, x.Providers.Count)
                == (y.IsEnabled, y.DeliveryIntervalMinutes, y.RetryAttempts, y.RetryIntervalMinutes, y.Providers.Count);

        public int GetHashCode(DeliverySettings obj) => obj.IsEnabled.GetHashCode();
    }
}
