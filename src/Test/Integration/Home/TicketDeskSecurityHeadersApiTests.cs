using Shouldly;

namespace Deskizr.Test.Integration.Home;

/// <summary>
/// Security review of 2026-12-20 (F-8): every answer of the API carries <c>X-Content-Type-Options: nosniff</c> and <c>X-Frame-Options: DENY</c>,
/// as the original's <c>Web.config:178-183</c> sends them on every answer; a public answer, a refused one and a not-found one.
/// </summary>
public sealed class TicketDeskSecurityHeadersApiTests(ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskSecurityHeadersApiTests> api)
    : IClassFixture<ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskSecurityHeadersApiTests>>
{
    [Theory]
    [Trait("Item", "P-000")]
    [InlineData("/health/live")]
    [InlineData("/api/auth/me")]
    [InlineData("/api/no-such-route")]
    public async Task Every_answer_forbids_sniffing_and_framing(string path)
    {
        using var client = api.CreateClient();

        using var response = await client.GetAsync(path);

        response.Headers.Where(header => header.Key is "X-Content-Type-Options" or "X-Frame-Options")
            .Select(header => $"{header.Key}: {string.Join(",", header.Value)}").Order(StringComparer.Ordinal)
            .ShouldBe(["X-Content-Type-Options: nosniff", "X-Frame-Options: DENY"]);
    }
}
