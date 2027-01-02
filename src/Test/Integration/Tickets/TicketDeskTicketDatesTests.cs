using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Bunit;
using Deskizr.Contracts.Tickets;
using Deskizr.Contracts.Users;
using Deskizr.Host.TicketDesk.Client;
using Deskizr.Host.TicketDesk.Client.Tickets;
using Deskizr.Host.TicketDesk.Client.Tickets.Pages;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// Slice 10a of the spec DesignSystem: the dates of a new ticket from the page to the database, in each language. The page, in the application's
/// frame on the client's real registrations, makes the request; the API, through its real entry point, stores it on a real SQL Server.
/// </summary>
public sealed class TicketDeskTicketDatesTests : DesignSystemContext, IClassFixture<ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskTicketDatesTests>>
{
    private readonly ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskTicketDatesTests> _api;

    private readonly ITicketApi _tickets = Substitute.For<ITicketApi>();

    public TicketDeskTicketDatesTests(ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskTicketDatesTests> api)
    {
        _api = api;
        Services.AddClient(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build());
        Services.AddFakeAuthApi();
        AddFakeSetupApi(ReadyDatabase);
        AddFakeProjectMenuApi();
        Services.RemoveAll<ITicketApi>();
        Services.AddSingleton(_tickets);
        JSInterop.Mode = JSRuntimeMode.Loose;
        var editor = JSInterop.SetupModule("./js/ticket-editor.js");
        editor.Mode = JSRuntimeMode.Loose;
        editor.Setup<TicketEditorValues>("read").SetResult(new TicketEditorValues("<p>With dates</p>", string.Empty, null, null, null));
        _tickets.GetNewTicketFormAsync(Arg.Any<CancellationToken>())
            .Returns(new NewTicketFormDto(true, false, 1, [new(1, "Default")], ["Problem"], ["Hardware"], null, false, null, "me", null, true));
    }

    /// <summary>24 December typed and 6 May, which is another day where the month comes first, picked in the calendar: both are the days stored.</summary>
    [Theory]
    [Trait("AC", "AC-16")]
    [InlineData("en-US", "12/24/2026", "5/1/2027", "05/06/2027")]
    [InlineData("de-DE", "24.12.2026", "1.5.2027", "06.05.2027")]
    [InlineData("pt-BR", "24/12/2026", "1/5/2027", "06/05/2027")]
    public async Task The_days_typed_and_picked_are_the_days_stored(string culture, string typed, string firstOfMay, string picked)
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        NewTicket? sent = null;
        _tickets.CreateTicketAsync(Arg.Do<NewTicket>(ticket => sent = ticket), Arg.Any<CancellationToken>()).Returns(new CreatedTicketDto(1));
        var cut = RenderInLayout(builder =>
        {
            builder.OpenComponent<NewTicketPage>(0);
            builder.CloseComponent();
        });
        cut.WaitForAssertion(() => cut.FindAll("#Title").Count.ShouldBe(1));

        cut.Find("#Title").Change($"Dates {culture}");
        cut.Choose("#TicketType", "Problem");
        cut.Choose("#Category", "Hardware");
        cut.Find("#DueDate").Change(typed);
        cut.Find("#TargetDate").Change(firstOfMay);
        cut.PickDay("#TargetDate", 6);
        cut.Find("main form").Submit();
        cut.WaitForAssertion(() => sent.ShouldNotBeNull());

        $"{sent!.DueDate}|{sent.TargetDate}|{sent.ResolutionDate}".ShouldBe($"{typed}|{picked}|");
        (await StoredAsync(sent, culture)).ShouldBe("2026-12-24|2027-05-06|");
    }

    /// <summary>Sends the page's request to the API as the visitor of this language and reads the dates of the ticket it stored.</summary>
    private async Task<string> StoredAsync(NewTicket ticket, string culture)
    {
        await SeedDatabase.StartAsync(_api, ("TicketDesk:DemoModeEnabled", "true"));
        using var client = _api.CreateClient();
        using var signIn = await client.PostAsJsonAsync("/api/auth/sign-in", new SignIn { UserNameOrEmail = "staff@example.com", Password = "123456" });
        signIn.EnsureSuccessStatusCode();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", (await signIn.Content.ReadFromJsonAsync<SessionDto>())!.Token); // a sign-in answers a session
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd(culture);
        using var response = await client.PostAsJsonAsync("/api/ticket/new", ticket);
        response.IsSuccessStatusCode.ShouldBeTrue(await response.Content.ReadAsStringAsync());
        var id = (await response.Content.ReadFromJsonAsync<CreatedTicketDto>())!.TicketId; // a created ticket answers its number
        return (await SeedDatabase.LinesAsync(
            _api, $"SELECT CONCAT(CONVERT(nvarchar(10), DueDate, 23), '|', CONVERT(nvarchar(10), TargetDate, 23), '|', CONVERT(nvarchar(10), ResolutionDate, 23)) FROM dbo.Tickets WHERE TicketId = {id};")).Single();
    }
}
