using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Contracts.Tickets;
using Deskizr.Contracts.Users;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// DEV-54 on the API, through its real entry point and container on a real database: the durations of a new ticket and of Edit are read in the
/// user's language, whatever the server's own number format (English and Belgian here), and a thousands separator is refused with the page's
/// message, never swallowed. The in-process twin of the duration tests of <c>NewTicketParityTests</c> and <c>TicketEditParityTests</c>.
/// </summary>
public sealed class TicketDeskTicketDurationApiTests(ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskTicketDurationApiTests> api)
    : IClassFixture<ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskTicketDurationApiTests>>
{
    private const string EnglishServer = "en-US";
    private const string BelgianServer = "fr-BE";

    private const string NewInEnglish = "2.50|The field Estimated Duration must be a number.|1.25|The field Estimated Duration must be a number.";
    private const string NewInGerman = "The field Geschätzte Bearbeitungsdauer must be a number.|2.50|The field Geschätzte Bearbeitungsdauer must be a number.|1.25";
    private const string NewInPortuguese = "The field Duração estimada must be a number.|2.50|The field Duração estimada must be a number.|1.25";
    private const string EditWithADot = "2.50|The value '2,5' is invalid.|1.25|The value '1,250' is invalid.";
    private const string EditWithAComma = "The value '2.5' is invalid.|2.50|The value '1.250' is invalid.|1.25";

    /// <summary>What becomes of 2.5, 2,5, 1.250 and 1,250 on a new ticket: the duration saved, or the message.</summary>
    [Theory]
    [Trait("Item", "P-011")]
    [Trait("Deviation", "DEV-54")]
    [InlineData(EnglishServer, "en-US", NewInEnglish)]
    [InlineData(EnglishServer, "de-DE", NewInGerman)]
    [InlineData(EnglishServer, "pt-BR", NewInPortuguese)]
    [InlineData(BelgianServer, "en-US", NewInEnglish)]
    [InlineData(BelgianServer, "de-DE", NewInGerman)]
    [InlineData(BelgianServer, "pt-BR", NewInPortuguese)]
    public async Task A_new_ticket_s_duration_is_read_in_the_user_s_language(string server, string culture, string expected)
    {
        await using var host = HostIn(server);
        using var client = await SignedInClientAsync(host, culture);

        string[] outcomes = [await CreateAsync(client, "2.5"), await CreateAsync(client, "2,5"), await CreateAsync(client, "1.250"), await CreateAsync(client, "1,250")];

        string.Join('|', outcomes).ShouldBe(expected);
    }

    /// <summary>What becomes of 2.5, 2,5, 1.250 and 1,250 on Edit: the duration saved, or the message.</summary>
    [Theory]
    [Trait("Item", "P-013")]
    [Trait("Deviation", "DEV-54")]
    [InlineData(EnglishServer, "en-US", EditWithADot)]
    [InlineData(EnglishServer, "de-DE", EditWithAComma)]
    [InlineData(EnglishServer, "pt-BR", EditWithAComma)]
    [InlineData(BelgianServer, "en-US", EditWithADot)]
    [InlineData(BelgianServer, "de-DE", EditWithAComma)]
    [InlineData(BelgianServer, "pt-BR", EditWithAComma)]
    public async Task Edit_s_duration_is_read_in_the_user_s_language(string server, string culture, string expected)
    {
        await using var host = HostIn(server);
        using var client = await SignedInClientAsync(host, culture);
        var id = await AssignedTicketAsync();

        string[] outcomes = [await EditAsync(client, id, "2.5"), await EditAsync(client, id, "2,5"), await EditAsync(client, id, "1.250"), await EditAsync(client, id, "1,250")];

        string.Join('|', outcomes).ShouldBe(expected);
    }

    /// <summary>Edit's form saved as it was filled keeps both durations and lists no change in the ticket's history.</summary>
    [Theory]
    [Trait("Item", "P-013")]
    [Trait("Deviation", "DEV-54")]
    [InlineData(EnglishServer, "en-US", "2.50|1250.50")]
    [InlineData(EnglishServer, "de-DE", "2,50|1250,50")]
    [InlineData(EnglishServer, "pt-BR", "2,50|1250,50")]
    [InlineData(BelgianServer, "en-US", "2.50|1250.50")]
    [InlineData(BelgianServer, "de-DE", "2,50|1250,50")]
    [InlineData(BelgianServer, "pt-BR", "2,50|1250,50")]
    public async Task Edit_saved_untouched_keeps_the_durations_and_lists_no_change(string server, string culture, string shown)
    {
        await using var host = HostIn(server);
        using var client = await SignedInClientAsync(host, culture);
        var id = await AssignedTicketAsync();
        await SeedDatabase.ExecuteAsync(api, $"UPDATE dbo.Tickets SET EstimatedDuration = 2.5, ActualDuration = 1250.5 WHERE TicketId = {id};");
        var form = await FormAsync(client, id);

        using var response = await PostEditAsync(client, id, form, form.EstimatedDuration);

        $"{form.EstimatedDuration}|{form.ActualDuration}".ShouldBe(shown);
        response.IsSuccessStatusCode.ShouldBeTrue(await response.Content.ReadAsStringAsync());
        (await LineAsync($"SELECT CONCAT(EstimatedDuration, '|', ActualDuration) FROM dbo.Tickets WHERE TicketId = {id};")).ShouldBe("2.50|1250.50");
        (await LineAsync($"SELECT TOP 1 Comment FROM dbo.TicketEvents WHERE TicketId = {id} ORDER BY EventId DESC;")).ShouldNotContain("<dd>");
    }

    /// <summary>The API on a server whose own number format is that of <paramref name="server"/>, the demo data seeded at its start.</summary>
    private WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program> HostIn(string server) => api.WithWebHostBuilder(builder =>
    {
        builder.UseSetting("TicketDesk:DemoModeEnabled", "true");
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<ServerCultureSetting>();
            services.AddSingleton(new ServerCultureSetting(CultureInfo.GetCultureInfo(server)));
        });
    });

    private async Task<string> CreateAsync(HttpClient client, string duration)
    {
        using var response = await client.PostAsJsonAsync("/api/ticket/new", new NewTicket
        {
            ProjectId = 1,
            Title = "Duration",
            TicketType = "Problem",
            Category = "Hardware",
            Details = "It smokes",
            IsHtml = true,
            EstimatedDuration = duration,
        });
        return response.IsSuccessStatusCode
            ? await SavedAsync((await response.Content.ReadFromJsonAsync<CreatedTicketDto>())!.TicketId)
            : await MessageAsync(response);
    }

    private async Task<string> EditAsync(HttpClient client, int id, string duration)
    {
        using var response = await PostEditAsync(client, id, await FormAsync(client, id), duration);
        return response.IsSuccessStatusCode ? await SavedAsync(id) : await MessageAsync(response);
    }

    private static Task<HttpResponseMessage> PostEditAsync(HttpClient client, int id, TicketEditFormDto form, string? estimated) =>
        client.PostAsJsonAsync($"/api/ticket/{id}/activity/EditTicketInfo", new TicketActivityValues(null, null, null, false, new TicketEditValues(
            form.ProjectId, form.Title, form.TicketType, form.Category, form.Priority, "test,moretest", form.DueDate, form.TargetDate, form.ResolutionDate,
            estimated, form.ActualDuration, form.Details, form.Owner)));

    private static async Task<TicketEditFormDto> FormAsync(HttpClient client, int id) =>
        (await client.GetFromJsonAsync<TicketActivityFormDto>($"/api/ticket/{id}/activity/EditTicketInfo"))!.Edit!;

    private static async Task<string> MessageAsync(HttpResponseMessage response)
    {
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.GetProperty("errors").GetProperty("EstimatedDuration").EnumerateArray().Single().GetString()!;
    }

    private Task<string> SavedAsync(int id) => LineAsync($"SELECT CONVERT(nvarchar(20), EstimatedDuration) FROM dbo.Tickets WHERE TicketId = {id};");

    private async Task<string> LineAsync(string sql) => (await SeedDatabase.LinesAsync(api, sql)).Single();

    /// <summary>Test Ticket A without durations, assigned to the help desk user, who may then edit it.</summary>
    private async Task<int> AssignedTicketAsync()
    {
        await SeedDatabase.ExecuteAsync(api, $"UPDATE dbo.Tickets SET AssignedTo = N'{DemoData.StaffUser}', EstimatedDuration = NULL, ActualDuration = NULL WHERE Title = N'Test Ticket A';");
        return int.Parse(await LineAsync("SELECT CONVERT(nvarchar(10), TicketId) FROM dbo.Tickets WHERE Title = N'Test Ticket A';"), CultureInfo.InvariantCulture);
    }

    private static async Task<HttpClient> SignedInClientAsync(WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program> host, string culture)
    {
        using var anonymous = host.CreateClient();
        using var signIn = await anonymous.PostAsJsonAsync("/api/auth/sign-in", new SignIn { UserNameOrEmail = "staff@example.com", Password = "123456" });
        signIn.EnsureSuccessStatusCode();
        var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", (await signIn.Content.ReadFromJsonAsync<SessionDto>())!.Token);
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd(culture);
        return client;
    }
}
