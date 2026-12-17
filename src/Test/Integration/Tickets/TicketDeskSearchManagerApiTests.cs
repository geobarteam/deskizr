using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Deskizr.Contracts.Tickets;
using Deskizr.Contracts.Users;
using Microsoft.AspNetCore.Mvc.Testing;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// Roadmap item P-017 on the API, through its real entry point and container on a real database the demo data was seeded into: the search
/// index management (<c>TicketDesk.Web.Client/Controllers/SearchManagerController.cs</c>), for administrators only, its actions POSTs
/// (DEV-7). The in-process twin of <c>SearchManagerParityTests</c>, for the mutation check.
/// </summary>
public sealed class TicketDeskSearchManagerApiTests(ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskSearchManagerApiTests> api)
    : IClassFixture<ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskSearchManagerApiTests>>, IAsyncLifetime
{
    private const string Admin = "admin@example.com";

    private readonly string _indexFolder = Path.Combine(Path.GetTempPath(), "Deskizr_Test_SearchIndex", "p017-" + Guid.NewGuid().ToString("N"));

    private WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program>? _host;

    private WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program> Host => _host!;

    public Task InitializeAsync()
    {
        _host = api.WithWebHostBuilder(builder => builder.UseSetting("TicketDesk:DemoModeEnabled", "true").UseSetting("TicketDesk:SearchIndexPath", _indexFolder));
        _ = _host.Server; // The start seeds the demo data and rebuilds the index from it.
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        if (_host is not null)
        {
            await _host.DisposeAsync();
        }
    }

    /// <summary>
    /// Remove deletes the index: a search then fails, as the original's searcher finds no index (<c>LuceneSearchLocatorProvider.cs:41</c>);
    /// populate rebuilds it from every ticket, and the search finds the ticket again at once.
    /// </summary>
    [Fact]
    [Trait("Item", "P-017")]
    public async Task Remove_deletes_the_index_and_populate_rebuilds_it_from_every_ticket()
    {
        using var client = await SignedInClientAsync(Admin);
        await FoundAsync(client, "K1"); // The rebuild at start is committed.

        using var removed = await client.PostAsync("/api/admin/search-manager/remove-index", null);
        removed.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        using (var failed = await client.GetAsync("/api/search?term=K1"))
        {
            failed.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        }

        using var populated = await client.PostAsync("/api/admin/search-manager/populate-index", null);
        populated.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        using var found = await client.GetAsync("/api/search?term=K1");
        found.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await found.Content.ReadFromJsonAsync<SearchResultsDto>())!.Tickets.Select(ticket => ticket.Title).ShouldBe(["Test Ticket K1"]);
    }

    /// <summary>The help desk and the internal users are refused both actions: administrators only (the original's <c>TdAuthorize</c>).</summary>
    [Theory]
    [Trait("Item", "P-017")]
    [InlineData("staff@example.com", "/api/admin/search-manager/remove-index")]
    [InlineData("staff@example.com", "/api/admin/search-manager/populate-index")]
    [InlineData("user@example.com", "/api/admin/search-manager/remove-index")]
    [InlineData("user@example.com", "/api/admin/search-manager/populate-index")]
    public async Task A_user_who_is_no_administrator_is_refused(string userName, string address)
    {
        using var client = await SignedInClientAsync(userName);

        using var response = await client.PostAsync(address, null);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await FoundAsync(client, "K1")).ShouldBe(1);
    }

    /// <summary>Searches until the term finds a ticket: the index is rebuilt in the background at start. Gives up after 30 seconds.</summary>
    private static async Task<int> FoundAsync(HttpClient client, string term)
    {
        var until = DateTime.UtcNow.AddSeconds(30);
        var count = await CountAsync(client, term);
        while (count == 0 && DateTime.UtcNow < until)
        {
            await Task.Delay(200);
            count = await CountAsync(client, term);
        }

        return count;
    }

    private static async Task<int> CountAsync(HttpClient client, string term)
    {
        using var response = await client.GetAsync($"/api/search?term={term}");
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<SearchResultsDto>())!.Tickets.Length;
    }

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
