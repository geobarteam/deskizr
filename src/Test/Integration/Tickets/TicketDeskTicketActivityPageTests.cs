using System.Net;
using Bunit;
using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client;
using Deskizr.Host.TicketDesk.Client.Tickets.Pages;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// P-012: the activity forms of a ticket's page rendered with bUnit on the client's real registrations (BR-13), only the API clients and
/// the browser faked: the in-process twin of <c>TicketWorkflowParityTests</c> for what the page does (<c>Views/TicketActivity/</c>,
/// <c>Scripts/ticketdesk/edit-ticket.js</c>: the form opened under the buttons, its comment required where the activity says so, Cancel,
/// and the ticket shown again after the post).
/// </summary>
public sealed class TicketDeskTicketActivityPageTests : DesignSystemContext
{
    private readonly ITicketApi _api = Substitute.For<ITicketApi>();

    private readonly BunitJSModuleInterop _editor;

    public TicketDeskTicketActivityPageTests()
    {
        System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("en-US");
        System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("en-US");
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        Services.AddFakeAuthApi();
        Services.RemoveAll<ITicketApi>();
        Services.AddSingleton(_api);
        JSInterop.Mode = JSRuntimeMode.Loose;
        _editor = JSInterop.SetupModule("./js/ticket-editor.js");
        _editor.Mode = JSRuntimeMode.Loose;
        _api.GetTicketAsync(4, Arg.Any<CancellationToken>()).Returns(Ticket("Regular User", "created the ticket"));
        _api.GetActivityFormAsync(4, "AddComment", Arg.Any<CancellationToken>()).Returns(new TicketActivityFormDto("AddComment", "Comment", true, true, null, null, null));
    }

    [Fact]
    [Trait("Item", "P-012")]
    public void An_activity_opens_its_form_and_its_post_shows_the_ticket_again()
    {
        _editor.Setup<string>("readComment").SetResult("Looked at it.");
        var cut = Render<TicketPage>(parameters => parameters.Add(page => page.TicketId, 4));
        cut.WaitForElement("#activityButtonsPanel button[data-ticket-activity='AddComment']").Click();

        cut.WaitForAssertion(() => Texts(cut, "#activityPanel button[type=submit]").ShouldBe(["Comment"]));
        Texts(cut, "#activityPanel label.control-label").ShouldBe(["Comment"]);
        Texts(cut, "#activityPanel .panel-footer a").ShouldBe(["Cancel"]);
        cut.FindAll("#activityPanel #wmd-input-activity").Count.ShouldBe(1);
        _editor.VerifyInvoke("startComment").Arguments[0].ShouldBe(true);
        _api.GetTicketAsync(4, Arg.Any<CancellationToken>()).Returns(Ticket("HelpDesk User", "added comment"));

        cut.Find("#activityPanel form").Submit();

        cut.WaitForAssertion(() => cut.FindAll("#activityPanel button[type=submit]").ShouldBeEmpty());
        Texts(cut, "[data-ticket-event] [data-event-title]").ShouldBe(["HelpDesk User added comment"]);
        _api.Received(1).PerformActivityAsync(4, "AddComment", new TicketActivityValues("Looked at it.", null, null, false), Arg.Any<CancellationToken>());
        _editor.VerifyInvoke("stopComment");
    }

    [Fact]
    [Trait("Item", "P-012")]
    public void A_required_comment_is_asked_for_and_cancel_closes_the_form()
    {
        _editor.Setup<string>("readComment").SetResult(string.Empty);
        var cut = Render<TicketPage>(parameters => parameters.Add(page => page.TicketId, 4));
        cut.WaitForElement("#activityButtonsPanel button[data-ticket-activity='AddComment']").Click();
        cut.WaitForElement("#activityPanel form");

        cut.Find("#activityPanel form").Submit();

        cut.WaitForAssertion(() => Texts(cut, "#activityPanel .validation-message").ShouldBe(["This field is required."]));
        _api.DidNotReceiveWithAnyArgs().PerformActivityAsync(default, default!, default!, default);

        cut.Find("#activityPanel .panel-footer a").Click();

        cut.WaitForAssertion(() => cut.FindAll("#activityPanel form").ShouldBeEmpty());
        _api.DidNotReceiveWithAnyArgs().PerformActivityAsync(default, default!, default!, default);
    }

    /// <summary>An activity without a required comment is sent without one; the Markdown editor stands in when the settings name it.</summary>
    [Fact]
    [Trait("Item", "P-012")]
    public void Assign_sends_the_user_and_the_priority_chosen()
    {
        _api.GetActivityFormAsync(4, "Assign", Arg.Any<CancellationToken>()).Returns(new TicketActivityFormDto(
            "Assign", "Assign", false, false, [new UserOptionDto("a", "Admin User"), new UserOptionDto("h", "HelpDesk User")], ["High", "Medium", "Low"], "Low"));
        _editor.Setup<string>("readComment").SetResult(string.Empty);
        var cut = Render<TicketPage>(parameters => parameters.Add(page => page.TicketId, 4));
        cut.WaitForElement("#activityButtonsPanel button[data-ticket-activity='Assign']").Click();

        cut.WaitForAssertion(() => Texts(cut, "#activityPanel label.control-label").ShouldBe(["Assigned To", "Priority", "Comment"]));
        Texts(cut, "#activityPanel #AssignedTo option").ShouldBe(["Admin User", "HelpDesk User"]);
        Texts(cut, "#activityPanel #Priority option").ShouldBe(["-- select --", "High", "Medium", "Low"]);
        cut.Find("#activityPanel #Priority").GetAttribute("value").ShouldBe("Low");
        cut.FindAll("#activityPanel #wmd-button-bar-activity").Count.ShouldBe(1);
        Texts(cut, "#activityPanel [data-text-editor] [role=tab]").ShouldBe(["Edit", "Preview"]);
        cut.Find("#activityPanel #AssignedTo").Change("h");
        cut.Find("#activityPanel #Priority").Change("High");

        cut.Find("#activityPanel form").Submit();

        cut.WaitForAssertion(() => _api.Received(1).PerformActivityAsync(4, "Assign", new TicketActivityValues(string.Empty, "h", "High", false), Arg.Any<CancellationToken>()));
    }

    /// <summary>Provide Info reactivates unless its box is cleared; Re-open's box is shown but not sent, as the original's form posts it under another name.</summary>
    [Theory]
    [Trait("Item", "P-012")]
    [InlineData("SupplyMoreInfo", "Provide Info", "Reactivate Ticket", true, false, false)]
    [InlineData("SupplyMoreInfo", "Provide Info", "Reactivate Ticket", true, true, true)]
    [InlineData("ReOpen", "Re-open", "Assign to me?", false, true, false)]
    public void The_status_box_is_sent_where_the_activity_reads_it(
        string activity, string displayName, string boxLabel, bool checkedFirst, bool check, bool reactivate)
    {
        _api.GetActivityFormAsync(4, activity, Arg.Any<CancellationToken>()).Returns(new TicketActivityFormDto(activity, displayName, true, true, null, null, null));
        _editor.Setup<string>("readComment").SetResult("Text.");
        var cut = Render<TicketPage>(parameters => parameters.Add(page => page.TicketId, 4));
        cut.WaitForElement($"#activityButtonsPanel button[data-ticket-activity='{activity}']").Click();

        cut.WaitForAssertion(() => Texts(cut, "#activityPanel label.control-label").ShouldBe(["Status", "Comment"]));
        Texts(cut, "#activityPanel label.checkbox-inline").ShouldBe([boxLabel]);
        cut.Find("#activityPanel label.checkbox-inline input").HasAttribute("checked").ShouldBe(checkedFirst);
        cut.Find("#activityPanel label.checkbox-inline input").Change(check);

        cut.Find("#activityPanel form").Submit();

        cut.WaitForAssertion(() => _api.Received(1).PerformActivityAsync(4, activity, new TicketActivityValues("Text.", null, null, reactivate), Arg.Any<CancellationToken>()));
    }

    /// <summary>
    /// Another activity's button replaces the open form, its editor stopped and started again on the module loaded once; another ticket
    /// closes it (written after the code, for the mutation check).
    /// </summary>
    [Fact]
    [Trait("Item", "P-012")]
    public void Another_activity_replaces_the_open_form_and_another_ticket_closes_it()
    {
        _api.GetActivityFormAsync(4, "Assign", Arg.Any<CancellationToken>()).Returns(new TicketActivityFormDto("Assign", "Assign", false, true, [], ["High"], "High"));
        _api.GetTicketAsync(5, Arg.Any<CancellationToken>()).Returns(Ticket("Regular User", "created the ticket") with { TicketId = 5 });
        var cut = Render<TicketPage>(parameters => parameters.Add(page => page.TicketId, 4));
        cut.WaitForElement("#activityButtonsPanel button[data-ticket-activity='AddComment']").Click();
        cut.WaitForAssertion(() => Texts(cut, "#activityPanel button[type=submit]").ShouldBe(["Comment"]));

        cut.Find("#activityButtonsPanel button[data-ticket-activity='Assign']").Click();

        cut.WaitForAssertion(() => Texts(cut, "#activityPanel button[type=submit]").ShouldBe(["Assign"]));
        _editor.VerifyInvoke("startComment", 2);
        _editor.VerifyInvoke("stopComment", 1);
        JSInterop.Invocations["import"].Count(import => ((string?)import.Arguments[0])!.Contains("ticket-editor", StringComparison.Ordinal)).ShouldBe(1); // an import always names its module

        cut.Render(parameters => parameters.Add(page => page.TicketId, 5));

        cut.WaitForAssertion(() => cut.FindAll("#activityPanel form").ShouldBeEmpty());
        _editor.VerifyInvoke("stopComment", 2);
    }

    /// <summary>
    /// A post the API refuses leaves the form open and the ticket as shown, as the original shows its form again; a comment the editor does
    /// not give is sent empty (written after the code, for the mutation check).
    /// </summary>
    [Fact]
    [Trait("Item", "P-012")]
    public async Task A_refused_activity_keeps_the_form()
    {
        _api.GetActivityFormAsync(4, "TakeOver", Arg.Any<CancellationToken>()).Returns(new TicketActivityFormDto("TakeOver", "Take Over", false, true, null, null, null));
        _api.PerformActivityAsync(4, "TakeOver", Arg.Any<TicketActivityValues>(), Arg.Any<CancellationToken>()).Returns(Task.FromException(await ForbiddenAsync()));
        _api.GetTicketAsync(4, Arg.Any<CancellationToken>()).Returns(Ticket("Regular User", "created the ticket") with { Activities = [new("TakeOver", "Take Over")] });
        var cut = Render<TicketPage>(parameters => parameters.Add(page => page.TicketId, 4));
        cut.WaitForElement("#activityButtonsPanel button[data-ticket-activity='TakeOver']").Click();
        cut.WaitForElement("#activityPanel form");

        cut.Find("#activityPanel form").Submit();

        cut.WaitForAssertion(() => _api.Received(1).PerformActivityAsync(4, "TakeOver", new TicketActivityValues(string.Empty, null, null, false), Arg.Any<CancellationToken>()));
        Texts(cut, "#activityPanel button[type=submit]").ShouldBe(["Take Over"]);
        await _api.Received(1).GetTicketAsync(4, Arg.Any<CancellationToken>());
    }

    /// <summary>A change of assignment with nobody to offer and a ticket without a priority sends neither (written after the code, for the mutation check).</summary>
    [Fact]
    [Trait("Item", "P-012")]
    public void An_assignment_without_users_or_priority_sends_none()
    {
        _api.GetActivityFormAsync(4, "Assign", Arg.Any<CancellationToken>()).Returns(new TicketActivityFormDto("Assign", "Assign", false, true, [], ["High"], null));
        _editor.Setup<string>("readComment").SetResult(string.Empty);
        var cut = Render<TicketPage>(parameters => parameters.Add(page => page.TicketId, 4));
        cut.WaitForElement("#activityButtonsPanel button[data-ticket-activity='Assign']").Click();
        cut.WaitForElement("#activityPanel form");

        cut.Find("#activityPanel form").Submit();

        cut.WaitForAssertion(() => _api.Received(1).PerformActivityAsync(4, "Assign", new TicketActivityValues(string.Empty, null, string.Empty, false), Arg.Any<CancellationToken>()));
    }

    /// <summary>
    /// A comment sent while its editor still starts, and sent again, is posted once, when the editor can be read: until then nothing is read
    /// or posted. The HTML editor's bare text area does not show, so nothing is typed into it.
    /// </summary>
    [Fact]
    [Trait("Item", "P-012")]
    public void A_comment_sent_twice_while_its_editor_starts_is_posted_once_it_is_there()
    {
        var start = _editor.SetupVoid("startComment", _ => true);
        _editor.Setup<string>("readComment").SetResult("Looked at it.");
        var cut = Render<TicketPage>(parameters => parameters.Add(page => page.TicketId, 4));
        cut.WaitForElement("#activityButtonsPanel button[data-ticket-activity='AddComment']").Click();
        cut.WaitForElement("#activityPanel form");

        cut.Find("#activityPanel #wmd-input-activity").HasAttribute("hidden").ShouldBeTrue();
        cut.Find("#activityPanel form").Submit();
        cut.Find("#activityPanel form").Submit();
        _editor.VerifyNotInvoke("readComment");
        start.SetVoidResult();

        cut.WaitForAssertion(() => cut.FindAll("#activityPanel form").ShouldBeEmpty());
        _api.Received(1).PerformActivityAsync(4, "AddComment", new TicketActivityValues("Looked at it.", null, null, false), Arg.Any<CancellationToken>());
    }

    /// <summary>Cancel while the activity still waits for its editor: nothing is posted when the editor comes.</summary>
    [Fact]
    [Trait("Item", "P-012")]
    public void An_activity_cancelled_while_it_waits_for_its_editor_is_not_posted()
    {
        _api.GetActivityFormAsync(4, "ReOpen", Arg.Any<CancellationToken>()).Returns(new TicketActivityFormDto("ReOpen", "Re-open", false, true, null, null, null));
        var start = _editor.SetupVoid("startComment", _ => true);
        _editor.Setup<string>("readComment").SetResult(string.Empty);
        var cut = Render<TicketPage>(parameters => parameters.Add(page => page.TicketId, 4));
        cut.WaitForElement("#activityButtonsPanel button[data-ticket-activity='ReOpen']").Click();
        cut.WaitForElement("#activityPanel form");

        cut.Find("#activityPanel form").Submit();
        cut.Find("#activityPanel .panel-footer a").Click();
        cut.WaitForAssertion(() => cut.FindAll("#activityPanel form").ShouldBeEmpty());
        start.SetVoidResult();

        _editor.VerifyNotInvoke("readComment");
        _api.DidNotReceiveWithAnyArgs().PerformActivityAsync(default, default!, default!, default);
    }

    private static async Task<Refit.ApiException> ForbiddenAsync()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://localhost:7028/api/ticket/4/activity/TakeOver");
        using var response = new HttpResponseMessage(HttpStatusCode.Forbidden) { RequestMessage = request };
        return await Refit.ApiException.Create(request, HttpMethod.Post, response, new Refit.RefitSettings());
    }

    private static List<string> Texts(IRenderedComponent<TicketPage> cut, string selector) =>
        [.. cut.FindAll(selector).Select(element => string.Join(' ', element.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)))];

    private static TicketDto Ticket(string eventBy, string eventDescription) => new(
        TicketId: 4,
        Title: "Fourth ticket",
        TicketStatus: "Active",
        TicketStatusName: "Active",
        ProjectName: "Default",
        Tags: [],
        Priority: "Low",
        Category: "Software",
        TicketType: "Problem",
        AssignedToName: null,
        OwnerName: "Regular User",
        LastUpdateByName: "HelpDesk User",
        LastUpdateDate: new DateTimeOffset(2026, 12, 24, 9, 30, 0, TimeSpan.FromHours(1)),
        CurrentStatusSetByName: "HelpDesk User",
        CurrentStatusDate: new DateTimeOffset(2026, 12, 23, 8, 0, 0, TimeSpan.FromHours(1)),
        CreatedByName: "Regular User",
        CreatedDate: new DateTimeOffset(2026, 12, 20, 19, 5, 0, TimeSpan.FromHours(1)),
        DueDate: null,
        TargetDate: null,
        ResolutionDate: null,
        EstimatedDuration: null,
        ActualDuration: null,
        DetailsHtml: "<p>Details</p>",
        Subscribers: [],
        IsSubscribed: false,
        Activities: [new("AddComment", "Comment"), new("SupplyMoreInfo", "Provide Info"), new("Assign", "Assign"), new("ReOpen", "Re-open")],
        Events: [new(eventBy, eventDescription, new DateTimeOffset(2026, 12, 20, 19, 5, 0, TimeSpan.FromHours(1)), null)],
        Files: []);
}
