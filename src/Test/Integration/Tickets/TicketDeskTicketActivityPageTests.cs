using System.Net;
using Bunit;
using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client;
using Deskizr.Host.TicketDesk.Client.Layout;
using Deskizr.Host.TicketDesk.Client.Tickets.Pages;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// P-012 and slice 13a of the spec DesignSystem: the activity forms of a ticket's page in the application's frame, rendered with bUnit on the client's real registrations (BR-13), only the API clients and
/// the browser faked: the in-process twin of <c>TicketWorkflowParityTests</c> for what the page does (<c>Views/TicketActivity/</c>,
/// <c>Scripts/ticketdesk/edit-ticket.js</c>: the form opened under the buttons, its comment required where the activity says so, Cancel,
/// and the ticket shown again after the post).
/// </summary>
public sealed class TicketDeskTicketActivityPageTests : DesignSystemContext
{
    /// <summary>The names of a form's fields, without the label a check box stands in.</summary>
    private const string Labels = "#activityPanel [data-activity-form] label:not(:has(input)), #activityPanel [data-activity-form] [data-group-label]";

    private const string Submit = "#activityPanel [data-dv=form-actions] button[type=submit]";

    private const string Cancel = "#activityPanel [data-dv=form-actions] [data-activity-cancel]";

    private const string Box = "#activityPanel [data-activity-form] label:has(input)";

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
        AddFakeSetupApi(ReadyDatabase);
        AddFakeProjectMenuApi();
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
        var cut = RenderTicket();
        cut.WaitForElement("#activityButtonsPanel button[data-ticket-activity='AddComment']").Click();

        cut.WaitForAssertion(() => cut.Texts(Submit).ShouldBe(["Comment"]));
        cut.Texts(Labels).ShouldBe(["Comment"]);
        cut.Texts(Cancel).ShouldBe(["Cancel"]);
        cut.FindAll("#activityPanel #wmd-input-activity").Count.ShouldBe(1);
        _editor.VerifyInvoke("startComment").Arguments[0].ShouldBe(true);
        _api.GetTicketAsync(4, Arg.Any<CancellationToken>()).Returns(Ticket("HelpDesk User", "added comment"));

        cut.Find("#activityPanel form").Submit();

        cut.WaitForAssertion(() => cut.FindAll(Submit).ShouldBeEmpty());
        cut.Texts("[data-ticket-event] [data-event-title]").ShouldBe(["HelpDesk User added comment"]);
        _api.Received(1).PerformActivityAsync(4, "AddComment", new TicketActivityValues("Looked at it.", null, null, false), Arg.Any<CancellationToken>());
        _editor.VerifyInvoke("stopComment");
    }

    /// <summary>
    /// Each of the 14 activities other than Edit: its button opens the fields it has, and its form, sent as it opens with a comment, asks for
    /// what it asked before.
    /// </summary>
    [Theory]
    [Trait("AC", "AC-20")]
    [InlineData("AddComment", "Comment", null, null, false)]
    [InlineData("TakeOver", "Comment", null, null, false)]
    [InlineData("Assign", "Assigned To|Priority|Comment", "a", "Low", false)]
    [InlineData("ReAssign", "Assigned To|Priority|Comment", "a", "Low", false)]
    [InlineData("Pass", "Assigned To|Priority|Comment", "a", "Low", false)]
    [InlineData("RequestMoreInfo", "Comment", null, null, false)]
    [InlineData("SupplyMoreInfo", "Status|Comment", null, null, true)]
    [InlineData("CancelMoreInfo", "Comment", null, null, false)]
    [InlineData("Resolve", "Comment", null, null, false)]
    [InlineData("Close", "Comment", null, null, false)]
    [InlineData("ForceClose", "Comment", null, null, false)]
    [InlineData("ReOpen", "Status|Comment", null, null, false)]
    [InlineData("GiveUp", "Comment", null, null, false)]
    [InlineData("ModifyAttachments", "Files|Comment", null, null, false)]
    public void Each_activity_opens_with_its_fields_and_sends_its_request(string activity, string fields, string? assignedTo, string? priority, bool reactivate)
    {
        _api.GetTicketAsync(4, Arg.Any<CancellationToken>()).Returns(Ticket("Regular User", "created the ticket") with { Activities = [new(activity, activity)] });
        _api.GetActivityFormAsync(4, activity, Arg.Any<CancellationToken>()).Returns(Form(activity, commentRequired: false));
        _editor.Setup<string>("readComment").SetResult("Text.");
        var cut = RenderTicket();
        cut.WaitForElement($"#activityButtonsPanel button[data-ticket-activity='{activity}']").Click();

        cut.WaitForAssertion(() => cut.Texts(Labels).ShouldBe(fields.Split('|')));
        cut.Texts(Submit).ShouldBe([activity]);
        cut.Find("#activityPanel form").Submit();

        cut.WaitForAssertion(() => _api.Received(1).PerformActivityAsync(4, activity, new TicketActivityValues("Text.", assignedTo, priority, reactivate), Arg.Any<CancellationToken>()));
        cut.WaitForAssertion(() => cut.FindAll("#activityPanel form").ShouldBeEmpty());
    }

    /// <summary>The activities whose comment is required say so at the comment and send nothing without one.</summary>
    [Theory]
    [Trait("AC", "AC-20")]
    [InlineData("AddComment")]
    [InlineData("SupplyMoreInfo")]
    [InlineData("RequestMoreInfo")]
    [InlineData("Resolve")]
    [InlineData("ReOpen")]
    [InlineData("GiveUp")]
    [InlineData("ForceClose")]
    public void An_activity_is_refused_without_its_required_comment(string activity)
    {
        _api.GetTicketAsync(4, Arg.Any<CancellationToken>()).Returns(Ticket("Regular User", "created the ticket") with { Activities = [new(activity, activity)] });
        _api.GetActivityFormAsync(4, activity, Arg.Any<CancellationToken>()).Returns(Form(activity, commentRequired: true));
        _editor.Setup<string>("readComment").SetResult(string.Empty);
        var cut = RenderTicket();
        cut.WaitForElement($"#activityButtonsPanel button[data-ticket-activity='{activity}']").Click();
        cut.WaitForElement("#activityPanel form");

        cut.Find("#activityPanel form").Submit();

        cut.WaitForAssertion(() => cut.Texts("#activityPanel [data-activity-form] [role=alert]").ShouldBe(["This field is required."]));
        cut.Texts(Submit).ShouldBe([activity]);
        _api.DidNotReceiveWithAnyArgs().PerformActivityAsync(default, default!, default!, default);
    }

    [Fact]
    [Trait("Item", "P-012")]
    public void A_required_comment_is_asked_for_and_cancel_closes_the_form()
    {
        _editor.Setup<string>("readComment").SetResult(string.Empty);
        var cut = RenderTicket();
        cut.WaitForElement("#activityButtonsPanel button[data-ticket-activity='AddComment']").Click();
        cut.WaitForElement("#activityPanel form");

        cut.Find("#activityPanel form").Submit();

        cut.WaitForAssertion(() => cut.Texts("#activityPanel .validation-message").ShouldBe(["This field is required."]));
        _api.DidNotReceiveWithAnyArgs().PerformActivityAsync(default, default!, default!, default);

        cut.Find(Cancel).Click();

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
        var cut = RenderTicket();
        cut.WaitForElement("#activityButtonsPanel button[data-ticket-activity='Assign']").Click();

        cut.WaitForAssertion(() => cut.Texts(Labels).ShouldBe(["Assigned To", "Priority", "Comment"]));
        (cut.Shown("#AssignedTo"), cut.Shown("#Priority")).ShouldBe(("Admin User", "Low"));
        cut.FindAll("#activityPanel #wmd-button-bar-activity").Count.ShouldBe(1);
        cut.Texts("#activityPanel [data-text-editor] [role=tab]").ShouldBe(["Edit", "Preview"]);
        cut.Choose("#activityPanel #AssignedTo", "HelpDesk User");
        cut.Choose("#activityPanel #Priority", "High");

        cut.Find("#activityPanel form").Submit();

        cut.WaitForAssertion(() => _api.Received(1).PerformActivityAsync(4, "Assign", new TicketActivityValues(string.Empty, "h", "High", false), Arg.Any<CancellationToken>()));
    }

    /// <summary>Assign offers the users and the priorities the API gives, in their order, with no priority first.</summary>
    [Fact]
    [Trait("AC", "AC-20")]
    public void Assign_offers_the_users_and_the_priorities()
    {
        _api.GetActivityFormAsync(4, "Assign", Arg.Any<CancellationToken>()).Returns(new TicketActivityFormDto(
            "Assign", "Assign", false, true, [new UserOptionDto("a", "Admin User"), new UserOptionDto("h", "HelpDesk User")], ["High", "Medium", "Low"], "Low"));
        var cut = RenderTicket();

        cut.WaitForElement("#activityButtonsPanel button[data-ticket-activity='Assign']").Click();

        cut.WaitForElement("#activityPanel #AssignedTo");
        cut.Options("#activityPanel #AssignedTo").ShouldBe(["Admin User", "HelpDesk User"]);
        cut.Options("#activityPanel #Priority").ShouldBe(["-- select --", "High", "Medium", "Low"]);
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
        var cut = RenderTicket();
        cut.WaitForElement($"#activityButtonsPanel button[data-ticket-activity='{activity}']").Click();

        cut.WaitForAssertion(() => cut.Texts(Labels).ShouldBe(["Status", "Comment"]));
        cut.Texts(Box).ShouldBe([boxLabel]);
        cut.Find($"{Box} input").HasAttribute("checked").ShouldBe(checkedFirst);
        cut.Find($"{Box} input").Change(check);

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
        var cut = RenderTicket();
        cut.WaitForElement("#activityButtonsPanel button[data-ticket-activity='AddComment']").Click();
        cut.WaitForAssertion(() => cut.Texts(Submit).ShouldBe(["Comment"]));

        cut.Find("#activityButtonsPanel button[data-ticket-activity='Assign']").Click();

        cut.WaitForAssertion(() => cut.Texts(Submit).ShouldBe(["Assign"]));
        _editor.VerifyInvoke("startComment", 2);
        _editor.VerifyInvoke("stopComment", 1);
        JSInterop.Invocations["import"].Count(import => ((string?)import.Arguments[0])!.Contains("ticket-editor", StringComparison.Ordinal)).ShouldBe(1); // an import always names its module

        cut.FindComponent<TicketPage>().Render(parameters => parameters.Add(page => page.TicketId, 5));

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
        var cut = RenderTicket();
        cut.WaitForElement("#activityButtonsPanel button[data-ticket-activity='TakeOver']").Click();
        cut.WaitForElement("#activityPanel form");

        cut.Find("#activityPanel form").Submit();

        cut.WaitForAssertion(() => _api.Received(1).PerformActivityAsync(4, "TakeOver", new TicketActivityValues(string.Empty, null, null, false), Arg.Any<CancellationToken>()));
        cut.Texts(Submit).ShouldBe(["Take Over"]);
        await _api.Received(1).GetTicketAsync(4, Arg.Any<CancellationToken>());
    }

    /// <summary>A change of assignment with nobody to offer and a ticket without a priority sends neither (written after the code, for the mutation check).</summary>
    [Fact]
    [Trait("Item", "P-012")]
    public void An_assignment_without_users_or_priority_sends_none()
    {
        _api.GetActivityFormAsync(4, "Assign", Arg.Any<CancellationToken>()).Returns(new TicketActivityFormDto("Assign", "Assign", false, true, [], ["High"], null));
        _editor.Setup<string>("readComment").SetResult(string.Empty);
        var cut = RenderTicket();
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
        var cut = RenderTicket();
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
        var cut = RenderTicket();
        cut.WaitForElement("#activityButtonsPanel button[data-ticket-activity='ReOpen']").Click();
        cut.WaitForElement("#activityPanel form");

        cut.Find("#activityPanel form").Submit();
        cut.Find(Cancel).Click();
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

    /// <summary>The form the API gives for an activity other than Edit, as far as the page draws it.</summary>
    private static TicketActivityFormDto Form(string activity, bool commentRequired) => activity switch
    {
        "Assign" or "ReAssign" or "Pass" => new(activity, activity, commentRequired, true, [new UserOptionDto("a", "Admin User")], ["High", "Low"], "Low"),
        _ => new(activity, activity, commentRequired, true, null, null, null, null, DemoMode: true),
    };

    /// <summary>The ticket's page in the application's frame, which holds the lists' choices.</summary>
    private IRenderedComponent<AppFrame> RenderTicket() =>
        RenderInLayout(builder =>
        {
            builder.OpenComponent<TicketPage>(0);
            builder.AddAttribute(1, nameof(TicketPage.TicketId), (int?)4);
            builder.CloseComponent();
        });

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
