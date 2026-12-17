using System.Net;
using System.Text;
using Bunit;
using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client;
using Deskizr.Host.TicketDesk.Client.Tickets;
using Deskizr.Host.TicketDesk.Client.Tickets.Pages;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Http;
using NSubstitute;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// P-013: Edit's form on a ticket's page rendered with bUnit on the client's real registrations (BR-13), only the API clients and the browser
/// faked: the in-process twin of <c>TicketEditParityTests</c> for what the page does (<c>_EditTicketInfo.cshtml</c>, <c>edit-ticket.js</c>'s
/// <c>renderActivityPanel</c>: the fields with the ticket's values, the editors started, the values sent, a refusal kept on the form).
/// </summary>
public sealed class TicketDeskTicketEditPageTests : BunitContext
{
    private readonly ITicketApi _api = Substitute.For<ITicketApi>();

    private readonly BunitJSModuleInterop _editor;

    public TicketDeskTicketEditPageTests()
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
        _editor.Setup<string>("readComment").SetResult("Updated.");
        _api.GetTicketAsync(4, Arg.Any<CancellationToken>()).Returns(Ticket());
    }

    /// <summary>
    /// A help desk user's form: every field with the ticket's value, the lists, the tags chosen, the details in the ticket's editor; the
    /// editors started on them; the values sent with what the editors hold, and the ticket shown again.
    /// </summary>
    [Fact]
    [Trait("Item", "P-013")]
    public void Edit_shows_the_ticket_in_its_fields_and_sends_what_was_changed()
    {
        _api.GetActivityFormAsync(4, "EditTicketInfo", Arg.Any<CancellationToken>()).Returns(Form(HelpDesk()));
        _editor.Setup<TicketEditorValues>("read").SetResult(new TicketEditorValues("New details.", "test,printer", "12/24/2026", string.Empty, string.Empty));
        var cut = Render<TicketPage>(parameters => parameters.Add(page => page.TicketId, 4));
        cut.WaitForElement("#activityButtonsPanel button[data-ticket-activity='EditTicketInfo']").Click();

        cut.WaitForAssertion(() => Texts(cut, "#activityPanel label.control-label").ShouldBe(
            ["Project", "Title", "Type", "Category", "Priority", "Tags", "Due Date", "Target Date", "Resolution Date", "Estimated Duration", "Actual Duration", "Details", "Owner", "Comment"]));
        Texts(cut, "#activityPanel #ProjectId option").ShouldBe(["-- select --", "Default", "NullSoft"]);
        cut.Find("#activityPanel #ProjectId").GetAttribute("value").ShouldBe("1");
        cut.Find("#activityPanel #Title").GetAttribute("value").ShouldBe("Fourth ticket");
        Texts(cut, "#activityPanel #TicketType option").ShouldBe(["-- select --", "Problem", "Question"]);
        cut.Find("#activityPanel #TicketType").GetAttribute("value").ShouldBe("Problem");
        cut.Find("#activityPanel #Category").GetAttribute("value").ShouldBe("Software");
        Texts(cut, "#activityPanel #Priority option").ShouldBe(["-- select --", "High", "Low"]);
        cut.Find("#activityPanel #Priority").GetAttribute("value").ShouldBe("Low");
        cut.FindAll("#activityPanel #ticketTags option[selected]").Select(option => option.TextContent).ShouldBe(["test", "moretest"]);
        cut.Find("#activityPanel #DueDateAsString").GetAttribute("value").ShouldBe("12/1/2026");
        cut.Find("#activityPanel #EstimatedDuration").GetAttribute("value").ShouldBe("2.50");
        cut.Find("#activityPanel #wmd-input-ticketDetails").GetAttribute("value").ShouldBe("Old details.");
        cut.FindAll("#activityPanel #wmd-button-bar-ticketDetails").Count.ShouldBe(1);
        Texts(cut, "#activityPanel #Owner option").ShouldBe(["Admin User", "Regular User"]);
        cut.Find("#activityPanel #Owner").GetAttribute("value").ShouldBe("r");
        Texts(cut, "#activityPanel button[type=submit]").ShouldBe(["Edit"]);
        _editor.VerifyInvoke("start").Arguments.Take(3).ShouldBe([false, true, "en-US"]);
        _editor.VerifyInvoke("startComment").Arguments[0].ShouldBe(true);

        cut.Find("#activityPanel #ProjectId").Change("2");
        cut.Find("#activityPanel #Title").Change("Printer jams");
        cut.Find("#activityPanel #TicketType").Change("Question");
        cut.Find("#activityPanel #Category").Change("Network");
        cut.Find("#activityPanel #Priority").Change("High");
        cut.Find("#activityPanel #EstimatedDuration").Change("3");
        cut.Find("#activityPanel #ActualDuration").Change("1");
        cut.Find("#activityPanel #Owner").Change("a");
        cut.Find("#activityPanel form").Submit();

        cut.WaitForAssertion(() => cut.FindAll("#activityPanel form").ShouldBeEmpty());
        _api.Received(1).PerformActivityAsync(
            4,
            "EditTicketInfo",
            new TicketActivityValues("Updated.", null, null, false, new TicketEditValues(2, "Printer jams", "Question", "Network", "High", "test,printer", "12/24/2026", string.Empty, string.Empty, "3", "1", "New details.", "a")),
            Arg.Any<CancellationToken>());
        _editor.VerifyInvoke("stop");
        _editor.VerifyInvoke("stopComment");
        _api.Received(2).GetTicketAsync(4, Arg.Any<CancellationToken>());
    }

    /// <summary>
    /// An internal user's form as the default permissions leave it, with one project: no project list, no priority, no tags, no owner; none of
    /// them sent but the ticket's project; the HTML editor for an HTML ticket.
    /// </summary>
    [Fact]
    [Trait("Item", "P-013")]
    public void The_fields_the_form_does_not_show_are_not_sent()
    {
        _api.GetActivityFormAsync(4, "EditTicketInfo", Arg.Any<CancellationToken>()).Returns(Form(HelpDesk() with
        {
            IsMultiProject = false,
            Projects = [new ProjectMenuItemDto(1, "Default")],
            Priorities = null,
            Tags = null,
            Owners = null,
            IsHtml = true,
        }));
        _editor.Setup<TicketEditorValues>("read").SetResult(new TicketEditorValues("<b>Old</b>", string.Empty, string.Empty, string.Empty, string.Empty));
        var cut = Render<TicketPage>(parameters => parameters.Add(page => page.TicketId, 4));
        cut.WaitForElement("#activityButtonsPanel button[data-ticket-activity='EditTicketInfo']").Click();

        cut.WaitForAssertion(() => Texts(cut, "#activityPanel label.control-label").ShouldBe(
            ["Title", "Type", "Category", "Due Date", "Target Date", "Resolution Date", "Estimated Duration", "Actual Duration", "Details", "Comment"]));
        cut.FindAll("#activityPanel #ProjectId, #activityPanel #Priority, #activityPanel #ticketTags, #activityPanel #Owner, #activityPanel #wmd-button-bar-ticketDetails").ShouldBeEmpty();
        _editor.VerifyInvoke("start").Arguments.Take(2).ShouldBe([true, false]);

        cut.Find("#activityPanel form").Submit();

        cut.WaitForAssertion(() => _api.Received(1).PerformActivityAsync(
            4,
            "EditTicketInfo",
            new TicketActivityValues("Updated.", null, null, false, new TicketEditValues(1, "Fourth ticket", "Problem", "Software", null, null, string.Empty, string.Empty, string.Empty, "2.50", string.Empty, "<b>Old</b>", null)),
            Arg.Any<CancellationToken>()));
    }

    /// <summary>
    /// A post the API refuses keeps the form as typed: a field's message under its field, a refusal of the whole form without one, as the
    /// original's form comes back with the binding's message or stays after its failed save.
    /// </summary>
    [Fact]
    [Trait("Item", "P-013")]
    public async Task A_refused_edit_keeps_the_form_with_the_field_messages()
    {
        _api.GetActivityFormAsync(4, "EditTicketInfo", Arg.Any<CancellationToken>()).Returns(Form(HelpDesk()));
        _editor.Setup<TicketEditorValues>("read").SetResult(new TicketEditorValues("Old details.", "test", string.Empty, string.Empty, string.Empty));
        _api.PerformActivityAsync(4, "EditTicketInfo", Arg.Any<TicketActivityValues>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException(await BadRequestAsync("""{"title":"One or more validation errors occurred.","status":400,"errors":{"EstimatedDuration":["The value 'abc' is invalid."],"":["The ticket is not valid."]}}""")));
        var cut = Render<TicketPage>(parameters => parameters.Add(page => page.TicketId, 4));
        cut.WaitForElement("#activityButtonsPanel button[data-ticket-activity='EditTicketInfo']").Click();
        cut.WaitForElement("#activityPanel form");
        cut.Find("#activityPanel #EstimatedDuration").Change("abc");

        cut.Find("#activityPanel form").Submit();

        cut.WaitForAssertion(() => Texts(cut, "#activityPanel .validation-message").ShouldBe(["The value 'abc' is invalid."]));
        cut.Find("#activityPanel #EstimatedDuration").GetAttribute("value").ShouldBe("abc");
        Texts(cut, "#activityPanel button[type=submit]").ShouldBe(["Edit"]);
        await _api.Received(1).GetTicketAsync(4, Arg.Any<CancellationToken>());
        _editor.VerifyNotInvoke("stop");
    }

    /// <summary>A ticket without a priority shows -- select -- and sends an empty priority, as the original's list posts it (written after the code, for the mutation check).</summary>
    [Fact]
    [Trait("Item", "P-013")]
    public void A_ticket_without_a_priority_sends_an_empty_one()
    {
        _api.GetActivityFormAsync(4, "EditTicketInfo", Arg.Any<CancellationToken>()).Returns(Form(HelpDesk() with { Priority = null }));
        _editor.Setup<TicketEditorValues>("read").SetResult(new TicketEditorValues("Old details.", "test", string.Empty, string.Empty, string.Empty));
        var cut = Render<TicketPage>(parameters => parameters.Add(page => page.TicketId, 4));
        cut.WaitForElement("#activityButtonsPanel button[data-ticket-activity='EditTicketInfo']").Click();
        cut.WaitForElement("#activityPanel form");

        cut.Find("#activityPanel form").Submit();

        cut.WaitForAssertion(() => _api.Received(1).PerformActivityAsync(
            4, "EditTicketInfo", Arg.Is<TicketActivityValues>(values => values.Edit!.Priority == string.Empty), Arg.Any<CancellationToken>()));
    }

    /// <summary>
    /// While Cancel stops the editors (each stop waits on the browser) the page starts none again on the closing form; the next Edit starts
    /// them again (written after the code, for the mutation check, after the parity test of Cancel found the restart).
    /// </summary>
    [Fact]
    [Trait("Item", "P-013")]
    public void The_editors_are_not_started_again_while_the_form_closes()
    {
        _api.GetActivityFormAsync(4, "EditTicketInfo", Arg.Any<CancellationToken>()).Returns(Form(HelpDesk()));
        var stop = _editor.SetupVoid("stopComment");
        var cut = Render<TicketPage>(parameters => parameters.Add(page => page.TicketId, 4));
        cut.WaitForElement("#activityButtonsPanel button[data-ticket-activity='EditTicketInfo']").Click();
        cut.WaitForElement("#activityPanel form");

        cut.Find("#activityPanel .panel-footer a").Click();
        cut.Render();

        _editor.VerifyInvoke("start", 1);
        _editor.VerifyInvoke("startComment", 1);
        stop.SetVoidResult();
        cut.WaitForAssertion(() => cut.FindAll("#activityPanel form").ShouldBeEmpty());

        cut.Find("#activityButtonsPanel button[data-ticket-activity='EditTicketInfo']").Click();

        cut.WaitForAssertion(() => _editor.VerifyInvoke("start", 2));
    }

    /// <summary>Edit's editors are stopped once, when its form closes; another activity's form closing later stops only its comment (written after the code, for the mutation check).</summary>
    [Fact]
    [Trait("Item", "P-013")]
    public void Edit_s_editors_are_stopped_once()
    {
        _api.GetActivityFormAsync(4, "EditTicketInfo", Arg.Any<CancellationToken>()).Returns(Form(HelpDesk()));
        _api.GetActivityFormAsync(4, "AddComment", Arg.Any<CancellationToken>()).Returns(new TicketActivityFormDto("AddComment", "Comment", true, true, null, null, null));
        var cut = Render<TicketPage>(parameters => parameters.Add(page => page.TicketId, 4));
        cut.WaitForElement("#activityButtonsPanel button[data-ticket-activity='EditTicketInfo']").Click();
        cut.WaitForElement("#activityPanel form");
        cut.Find("#activityPanel .panel-footer a").Click();
        cut.WaitForAssertion(() => cut.FindAll("#activityPanel form").ShouldBeEmpty());

        cut.Find("#activityButtonsPanel button[data-ticket-activity='AddComment']").Click();
        cut.WaitForElement("#activityPanel form");
        cut.Find("#activityPanel .panel-footer a").Click();

        cut.WaitForAssertion(() => _editor.VerifyInvoke("stopComment", 2));
        _editor.VerifyInvoke("stop", 1);
    }

    private static TicketActivityFormDto Form(TicketEditFormDto edit) => new("EditTicketInfo", "Edit", false, true, null, null, null, edit);

    private static TicketEditFormDto HelpDesk() => new(
        IsMultiProject: true,
        Projects: [new ProjectMenuItemDto(1, "Default"), new ProjectMenuItemDto(2, "NullSoft")],
        ProjectId: 1,
        Title: "Fourth ticket",
        TicketTypes: ["Problem", "Question"],
        TicketType: "Problem",
        Categories: ["Software", "Network"],
        Category: "Software",
        Priorities: ["High", "Low"],
        Priority: "Low",
        Tags: ["test", "moretest"],
        DueDate: "12/1/2026",
        TargetDate: string.Empty,
        ResolutionDate: string.Empty,
        EstimatedDuration: "2.50",
        ActualDuration: string.Empty,
        IsHtml: false,
        Details: "Old details.",
        Owners: [new UserOptionDto("a", "Admin User"), new UserOptionDto("r", "Regular User")],
        Owner: "r");

    private static async Task<Refit.ApiException> BadRequestAsync(string problem)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://localhost:7028/api/ticket/4/activity/EditTicketInfo");
        using var response = new HttpResponseMessage(HttpStatusCode.BadRequest) { RequestMessage = request, Content = new StringContent(problem, Encoding.UTF8, "application/problem+json") };
        return await Refit.ApiException.Create(request, HttpMethod.Post, response, Refit.RefitSettings.ForJsonContext(ApiJsonContext.Default));
    }

    private static List<string> Texts(IRenderedComponent<TicketPage> cut, string selector) =>
        [.. cut.FindAll(selector).Select(element => string.Join(' ', element.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)))];

    private static TicketDto Ticket() => new(
        TicketId: 4,
        Title: "Fourth ticket",
        TicketStatus: "Active",
        TicketStatusName: "Active",
        ProjectName: "Default",
        Tags: ["test", "moretest"],
        Priority: "Low",
        Category: "Software",
        TicketType: "Problem",
        AssignedToName: "HelpDesk User",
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
        DetailsHtml: "<p>Old details.</p>",
        Subscribers: [],
        IsSubscribed: false,
        Activities: [new("AddComment", "Comment"), new("EditTicketInfo", "Edit")],
        Events: [new("Regular User", "created the ticket", new DateTimeOffset(2026, 12, 20, 19, 5, 0, TimeSpan.FromHours(1)), null)],
        Files: []);
}

/// <summary>P-013: Edit's post through the real Refit client, only the network faked: its route, its JSON, and a refusal's field messages.</summary>
public sealed class TicketDeskTicketEditClientTests : BunitContext
{
    private readonly EditNetwork _network = new();

    public TicketDeskTicketEditClientTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        Services.ConfigureAll<HttpClientFactoryOptions>(options => options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = _network));
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    [Trait("Item", "P-013")]
    public async Task Edit_takes_the_activity_route_and_reads_a_refusal_by_field()
    {
        var tickets = Services.GetRequiredService<ITicketServiceDelegate>();
        var values = new TicketActivityValues("c", null, null, false, new TicketEditValues(1, "T", "Problem", "Software", null, "a,b", "", "", "", "abc", "", "D", null));

        var refused = await tickets.EditTicketAsync(400, values, CancellationToken.None);
        var done = await tickets.EditTicketAsync(5, values, CancellationToken.None);

        refused.Errors.ShouldBe([new KeyValuePair<string, string>("EstimatedDuration", "The value 'abc' is invalid.")]);
        (done.Value, done.Errors.Count).ShouldBe((true, 0));
        _network.Requests[1].ShouldBe(
            """POST https://localhost:7028/api/ticket/5/activity/EditTicketInfo {"comment":"c","assignedTo":null,"priority":null,"reactivate":false,"edit":{"projectId":1,"title":"T","ticketType":"Problem","category":"Software","priority":null,"tagList":"a,b","dueDate":"","targetDate":"","resolutionDate":"","estimatedDuration":"abc","actualDuration":"","details":"D","owner":null}}""");
    }

    /// <summary>The network: 400 with a field's message for ticket 400, 204 otherwise, and keeps what was asked.</summary>
    private sealed class EditNetwork : HttpMessageHandler
    {
        public List<string> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add($"{request.Method} {request.RequestUri} {await request.Content!.ReadAsStringAsync(cancellationToken)}");
            return request.RequestUri!.AbsolutePath.StartsWith("/api/ticket/400/", StringComparison.Ordinal)
                ? new HttpResponseMessage(HttpStatusCode.BadRequest)
                {
                    RequestMessage = request,
                    Content = new StringContent("""{"title":"One or more validation errors occurred.","status":400,"errors":{"EstimatedDuration":["The value 'abc' is invalid."]}}""", Encoding.UTF8, "application/problem+json"),
                }
                : new HttpResponseMessage(HttpStatusCode.NoContent) { RequestMessage = request };
        }
    }
}
