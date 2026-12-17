using System.Net;
using System.Text;
using Bunit;
using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client;
using Deskizr.Host.TicketDesk.Client.Tickets;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// P-023 on the client's real registrations with its real Refit client, only the network faked: each call goes to its route on the
/// configured address, and its answer is read back.
/// </summary>
public sealed class TicketDeskPushNotificationSettingsClientTests : BunitContext
{
    private readonly List<(HttpMethod Method, Uri? Uri, string? Body)> _requested = [];

    public TicketDeskPushNotificationSettingsClientTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.ConfigureAll<HttpClientFactoryOptions>(options => options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = new RecordingHandler(_requested)));
    }

    [Fact]
    [Trait("Item", "P-023")]
    public async Task Each_call_goes_to_its_route_and_its_answer_is_read()
    {
        var settings = Services.GetRequiredService<INotificationSettingsServiceDelegate>();

        var page = await settings.GetAsync(CancellationToken.None);
        page.Error.ShouldBeNull();
        page.Value!.Settings.RetryAttempts.ShouldBe(4);
        page.Value.Providers.ShouldBe([new DeliveryProviderDto("Smtp, A", "smtp", "SMTP Provider (Email)", true)]);
        (await settings.UpdateAsync(new NotificationSettingsForm { RetryAttempts = 1 }, CancellationToken.None)).Value!.DemoMode.ShouldBeFalse();
        (await settings.GetProviderAsync("smtp", CancellationToken.None)).Error.ShouldNotBeNull();
        (await settings.UpdateProviderAsync("smtp", new DeliveryProviderForm { IsEnabled = true, Values = new() { ["SmtpServer"] = "x" } }, CancellationToken.None)).ShouldBeEmpty();

        _requested.Select(request => $"{request.Method} {request.Uri}").ShouldBe([
            "GET https://localhost:7028/api/admin/push-notification-settings",
            "POST https://localhost:7028/api/admin/push-notification-settings",
            "GET https://localhost:7028/api/admin/push-notification-settings/providers/smtp",
            "POST https://localhost:7028/api/admin/push-notification-settings/providers/smtp"]);
        _requested[1].Body!.ShouldContain("\"retryAttempts\":1");
        _requested[3].Body.ShouldBe("""{"isEnabled":true,"values":{"SmtpServer":"x"}}""");
    }

    private sealed class RecordingHandler(List<(HttpMethod Method, Uri? Uri, string? Body)> requested) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            requested.Add((request.Method, request.RequestUri, body));
            if (request.RequestUri!.AbsolutePath.EndsWith("/smtp", StringComparison.Ordinal))
            {
                return request.Method == HttpMethod.Get
                    ? new HttpResponseMessage(HttpStatusCode.NotFound) { RequestMessage = request, Content = new StringContent("""{"title":"Not found","status":404}""", Encoding.UTF8, "application/problem+json") }
                    : new HttpResponseMessage(HttpStatusCode.NoContent) { RequestMessage = request };
            }

            const string Answer = """
                {"demoMode":false,"settings":{"retryAttempts":4},"providers":[{"providerAssemblyQualifiedName":"Smtp, A","kind":"smtp","name":"SMTP Provider (Email)","isEnabled":true}]}
                """;
            return new HttpResponseMessage(HttpStatusCode.OK) { RequestMessage = request, Content = new StringContent(Answer, Encoding.UTF8, "application/json") };
        }
    }
}
