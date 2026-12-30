using System.Text.Json.Nodes;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Application.Tickets.Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;

namespace Deskizr.Test.Unit.Tickets;

/// <summary>
/// DEV-47 on the gateway: a failure of one item's send that happens before any SMTP exchange (a sender <c>MailAddress</c> refuses) is
/// answered as not sent, a failed attempt of the item; only the round's cancellation goes through, ending the round.
/// </summary>
public sealed class NotificationDeliveryGatewayTests
{
    private static readonly QueuedMail s_mail = new("Ticket #7 : Printer jams", 7, false, false, "<p>html</p>", "text");

    private static readonly DeliveryDestination s_destination = new("email", "staff@example.com", "HelpDesk User");

    private readonly NotificationDeliveryGateway _gateway = new(new SendGridSetting(null), NullLogger<NotificationDeliveryGateway>.Instance);

    [Fact]
    [Trait("Item", "P-022")]
    [Trait("Deviation", "DEV-47")]
    public async Task A_sender_mailaddress_refuses_is_answered_as_not_sent()
    {
        var provider = Smtp("not a sender");

        var sent = await _gateway.SendAsync(41, provider, s_mail, s_destination, CancellationToken.None);

        sent.ShouldBeFalse();
    }

    [Fact]
    [Trait("Item", "P-022")]
    [Trait("Deviation", "DEV-47")]
    public async Task The_rounds_cancellation_goes_through()
    {
        using var stopping = new CancellationTokenSource();
        await stopping.CancelAsync();
        var provider = Smtp("helpdesk@example.com");

        await Should.ThrowAsync<OperationCanceledException>(() => _gateway.SendAsync(42, provider, s_mail, s_destination, stopping.Token));
    }

    private static DeliveryProviderSetting Smtp(string fromAddress) =>
        new(DeliveryProviderKind.Smtp, true, JsonNode.Parse($$"""{"SmtpServer":"localhost","SmtpPort":2599,"SmtpFromAddress":"{{fromAddress}}"}""")!.AsObject());
}
