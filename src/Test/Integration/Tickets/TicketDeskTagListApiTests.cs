using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Deskizr.Contracts.Tickets;
using Deskizr.Contracts.Users;
using Microsoft.AspNetCore.Mvc.Testing;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// Roadmap item P-007 on the API, through its real entry point and container on a real database the demo data was seeded into: the
/// tag list of the original's <c>AutoCompleteController.TagList</c> (<c>TicketDesk.Web.Client/Controllers/AutoCompleteController.cs:31-48</c>),
/// for the ticket users only. The in-process twin of <c>TagAutoCompleteParityTests</c>, for the mutation check.
/// </summary>
public sealed class TicketDeskTagListApiTests(ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskTagListApiTests> api)
    : IClassFixture<ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskTagListApiTests>>, IAsyncLifetime
{
    private const string Route = "/api/auto-complete/tag-list";

    private WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program>? _host;

    public async Task InitializeAsync()
    {
        _host = api.WithWebHostBuilder(builder => builder.UseSetting("TicketDesk:DemoModeEnabled", "true"));
        _ = _host.Server; // The start seeds the demo data: the tickets and the demo users.
        await SeedDatabase.ExecuteAsync(api, """
            DELETE FROM dbo.TicketTags WHERE TagName LIKE N'p0%' OR TagName = N'zz p007';
            INSERT INTO dbo.TicketTags (TagName, TicketId) VALUES
                (N'p007-k', 1), (N'p007-b', 1), (N'p007-a', 2), (N'p007-c', 2), (N'p007-d', 3), (N'p007-e', 3), (N'p007-f', 4), (N'p007-g', 4),
                (N'p007-h', 5), (N'p007-i', 5), (N'p007-j', 6), (N'P007-L', 6), (N'p007-b', 7), (N'p0%7x', 7), (N'p0_7y', 8), (N'p0[7z', 8),
                (N'zz p007', 9);
            """);
    }

    public async Task DisposeAsync()
    {
        if (_host is not null)
        {
            await _host.DisposeAsync();
        }
    }

    [Theory]
    [Trait("Item", "P-007")]
    [InlineData("p007-b", new[] { "p007-b" })]
    [InlineData("P007", new[] { "p007-a", "p007-b", "p007-c", "p007-d", "p007-e", "p007-f", "p007-g", "p007-h", "p007-i", "p007-j" })]
    [InlineData("p0", new[] { "p0%7x", "p0[7z", "p0_7y", "p007-a", "p007-b", "p007-c", "p007-d", "p007-e", "p007-f", "p007-g" })]
    [InlineData("p0%", new[] { "p0%7x" })]
    [InlineData("p0_", new[] { "p0_7y" })]
    [InlineData("p0[", new[] { "p0[7z" })]
    [InlineData("zz", new[] { "zz p007" })]
    [InlineData(" p0", new string[0])]
    [InlineData("", new[] { "moretest", "p0%7x", "p0[7z", "p0_7y", "p007-a", "p007-b", "p007-c", "p007-d", "p007-e", "p007-f" })]
    [InlineData(null, new string[0])]
    public async Task The_tag_list_has_the_distinct_names_that_start_with_the_term_at_most_ten(string? term, string[] expected)
    {
        using var client = await SignedInClientAsync("staff@example.com");

        using var response = await client.GetAsync(term is null ? Route : Route + "?term=" + Uri.EscapeDataString(term));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<TagSuggestionDto[]>()).ShouldBe(expected.Select(name => new TagSuggestionDto(name, name)));
    }

    [Fact]
    [Trait("Item", "P-007")]
    public async Task The_answer_names_its_fields_id_and_text()
    {
        using var client = await SignedInClientAsync("admin@example.com");

        using var response = await client.GetAsync(Route + "?term=p007-b");

        (await response.Content.ReadAsStringAsync()).ShouldBe("""[{"id":"p007-b","text":"p007-b"}]""");
    }

    [Theory]
    [Trait("Item", "P-007")]
    [InlineData("user@example.com")]
    [InlineData("admin@example.com")]
    public async Task Every_ticket_user_gets_the_tag_list(string userName)
    {
        using var client = await SignedInClientAsync(userName);

        using var response = await client.GetAsync(Route + "?term=p007-b");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    [Trait("Item", "P-007")]
    public async Task A_pending_user_is_refused()
    {
        await SeedDatabase.ExecuteAsync(api, $"""
            IF NOT EXISTS (SELECT 1 FROM dbo.IdentityUsers WHERE UserName = N'p007-pending')
            BEGIN
                DECLARE @id nvarchar(128) = CONVERT(nvarchar(128), NEWID());
                INSERT INTO dbo.IdentityUsers (Id, DisplayName, Email, EmailConfirmed, PasswordHash, SecurityStamp, PhoneNumber, PhoneNumberConfirmed,
                    TwoFactorEnabled, LockoutEndDateUtc, LockoutEnabled, AccessFailedCount, UserName)
                SELECT @id, N'Pending Tagger', N'p007-pending@elsewhere.test', 0, PasswordHash, SecurityStamp, NULL, 0, 0, NULL, 1, 0, N'p007-pending'
                FROM dbo.IdentityUsers WHERE UserName = N'user@example.com';
                INSERT INTO dbo.IdentityUserRoles (UserId, RoleId) SELECT @id, Id FROM dbo.IdentityRoles WHERE Name = N'{TicketDeskRoles.PendingUsers}';
            END
            """);
        using var client = await SignedInClientAsync("p007-pending");

        using var response = await client.GetAsync(Route + "?term=p007-b");

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    private WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program> Host => _host ?? throw new InvalidOperationException("Not initialized.");

    private async Task<HttpClient> SignedInClientAsync(string userName)
    {
        using var anonymous = Host.CreateClient();
        using var signIn = await anonymous.PostAsJsonAsync("/api/auth/sign-in", new SignIn { UserNameOrEmail = userName, Password = "123456" });
        signIn.EnsureSuccessStatusCode();
        var client = Host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", (await signIn.Content.ReadFromJsonAsync<SessionDto>())!.Token);
        return client;
    }
}
