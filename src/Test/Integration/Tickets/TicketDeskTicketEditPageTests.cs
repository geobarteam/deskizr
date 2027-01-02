using System.Net;
using System.Text;
using Bunit;
using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client;
using Deskizr.Host.TicketDesk.Client.Layout;
using Deskizr.Host.TicketDesk.Client.Tickets;
using Deskizr.Host.TicketDesk.Client.Tickets.Pages;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// P-013 and slice 13b of the spec DesignSystem: Edit's form on a ticket's page in the application's frame, rendered with bUnit on the client's real registrations (BR-13), only the API clients and the browser
/// faked: the in-process twin of <c>TicketEditParityTests</c> for what the page does (<c>_EditTicketInfo.cshtml</c>, <c>edit-ticket.js</c>'s
/// <c>renderActivityPanel</c>: the fields with the ticket's values, the editors started, the values sent, a refusal kept on the form).
/// </summary>
public sealed class TicketDeskTicketEditPageTests : DesignSystemContext
{
    /// <summary>The names of the form's fields, without the label a check box stands in.</summary>
    private const string Labels = "#activityPanel [data-activity-form] label:not(:has(input))";

    private const string Submit = "#activityPanel [data-dv=form-actions] button[type=submit]";

    private const string Cancel = "#activityPanel [data-dv=form-actions] [data-activity-cancel]";

    private const string Messages = "#activityPanel [id$=-error]";

    private const string Tags = "#activityPanel [data-tag]";

    private const string TagField = "#activityPanel #ticketTags";

    private readonly ITicketApi _api = Substitute.For<ITicketApi>();

    private readonly ITicketsApi _lists = Substitute.For<ITicketsApi>();

    private readonly BunitJSModuleInterop _editor;

    public TicketDeskTicketEditPageTests()
    {
        UseCulture("en-US");
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        Services.AddFakeAuthApi();
        Services.RemoveAll<ITicketApi>();
        Services.AddSingleton(_api);
        AddFakeSetupApi(ReadyDatabase);
        AddFakeProjectMenuApi();
        Services.RemoveAll<ITicketsApi>();
        Services.AddSingleton(_lists);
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
    [Trait("AC", "AC-20")]
    [Trait("AC", "AC-16")]
    public void Edit_shows_the_ticket_in_its_fields_and_sends_what_was_changed()
    {
        _api.GetActivityFormAsync(4, "EditTicketInfo", Arg.Any<CancellationToken>()).Returns(Form(HelpDesk()));
        _editor.Setup<TicketEditorValues>("read").SetResult(new TicketEditorValues("New details."));
        var cut = RenderEdit();

        cut.WaitForAssertion(() => cut.Texts(Labels).ShouldBe(
            ["Project", "Title", "Type", "Category", "Priority", "Tags", "Due Date", "Target Date", "Resolution Date", "Estimated Duration", "Actual Duration", "Details", "Owner", "Comment"]));
        (cut.Shown("#ProjectId"), cut.Shown("#Title"), cut.Shown("#TicketType"), cut.Shown("#Category"), cut.Shown("#Priority"), cut.Shown("#Owner"))
            .ShouldBe(("Default", "Fourth ticket", "Problem", "Software", "Low", "Regular User"));
        (cut.Shown("#DueDate"), cut.Shown("#EstimatedDuration")).ShouldBe(("12/1/2026", "2.50"));
        cut.Texts(Tags).ShouldBe(["test", "moretest"]);
        cut.Texts("#activityPanel label:has(#affectsCustomer)").ShouldBe(["Affects Customer"]);
        cut.Find("#activityPanel #wmd-input-ticketDetails").GetAttribute("value").ShouldBe("Old details.");
        cut.FindAll("#activityPanel #wmd-button-bar-ticketDetails").Count.ShouldBe(1);
        cut.Texts("#activityPanel [data-text-editor] [role=tab]").ShouldBe(["Edit", "Preview"]);
        cut.Texts(Submit).ShouldBe(["Edit"]);
        _editor.VerifyInvoke("start").Arguments[0].ShouldBe(false);
        _editor.VerifyInvoke("startComment").Arguments[0].ShouldBe(true);

        cut.Choose("#ProjectId", "NullSoft");
        cut.Find("#activityPanel #Title").Change("Printer jams");
        cut.Choose("#TicketType", "Question");
        cut.Choose("#Category", "Network");
        cut.Choose("#Priority", "High");
        cut.FindAll($"{Tags} button")[1].Click();
        cut.Find(TagField).Input("printer,");
        cut.Find("#activityPanel #DueDate").Change("12/24/2026");
        cut.Find("#activityPanel #EstimatedDuration").Change("3");
        cut.Find("#activityPanel #ActualDuration").Change("1");
        cut.Choose("#Owner", "Admin User");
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

    /// <summary>Edit's lists offer what the API gives, in its order, with none first where a field may have none.</summary>
    [Fact]
    [Trait("AC", "AC-20")]
    public void Edit_offers_the_choices_of_each_list()
    {
        _api.GetActivityFormAsync(4, "EditTicketInfo", Arg.Any<CancellationToken>()).Returns(Form(HelpDesk()));

        var cut = RenderEdit();

        cut.Options("#ProjectId").ShouldBe(["-- select --", "Default", "NullSoft"]);
        cut.Options("#TicketType").ShouldBe(["-- select --", "Problem", "Question"]);
        cut.Options("#Category").ShouldBe(["-- select --", "Software", "Network"]);
        cut.Options("#Priority").ShouldBe(["-- select --", "High", "Low"]);
        cut.Options("#Owner").ShouldBe(["Admin User", "Regular User"]);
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
        _editor.Setup<TicketEditorValues>("read").SetResult(new TicketEditorValues("<b>Old</b>"));
        var cut = RenderEdit();

        cut.WaitForAssertion(() => cut.Texts(Labels).ShouldBe(
            ["Title", "Type", "Category", "Due Date", "Target Date", "Resolution Date", "Estimated Duration", "Actual Duration", "Details", "Comment"]));
        cut.FindAll("#activityPanel #ProjectId, #activityPanel #Priority, #activityPanel #ticketTags, #activityPanel #Owner, #activityPanel #wmd-button-bar-ticketDetails").ShouldBeEmpty();
        _editor.VerifyInvoke("start").Arguments[0].ShouldBe(true);

        cut.Find("#activityPanel form").Submit();

        cut.WaitForAssertion(() => _api.Received(1).PerformActivityAsync(
            4,
            "EditTicketInfo",
            new TicketActivityValues("Updated.", null, null, false, new TicketEditValues(1, "Fourth ticket", "Problem", "Software", null, null, "12/1/2026", string.Empty, string.Empty, "2.50", string.Empty, "<b>Old</b>", null)),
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
        _editor.Setup<TicketEditorValues>("read").SetResult(new TicketEditorValues("Old details."));
        _api.PerformActivityAsync(4, "EditTicketInfo", Arg.Any<TicketActivityValues>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException(await BadRequestAsync("""{"title":"One or more validation errors occurred.","status":400,"errors":{"EstimatedDuration":["The value 'abc' is invalid."],"":["The ticket is not valid."]}}""")));
        var cut = RenderEdit();
        cut.Find("#activityPanel #EstimatedDuration").Change("abc");

        cut.Find("#activityPanel form").Submit();

        cut.WaitForAssertion(() => cut.Texts(Messages).ShouldBe(["The value 'abc' is invalid."]));
        cut.Find("#activityPanel #EstimatedDuration").GetAttribute("value").ShouldBe("abc");
        cut.Texts(Submit).ShouldBe(["Edit"]);
        await _api.Received(1).GetTicketAsync(4, Arg.Any<CancellationToken>());
        _editor.VerifyNotInvoke("stop");
    }

    /// <summary>A ticket without a priority shows -- select -- and sends an empty priority, as the original's list posts it (written after the code, for the mutation check).</summary>
    [Fact]
    [Trait("Item", "P-013")]
    public void A_ticket_without_a_priority_sends_an_empty_one()
    {
        _api.GetActivityFormAsync(4, "EditTicketInfo", Arg.Any<CancellationToken>()).Returns(Form(HelpDesk() with { Priority = null }));
        _editor.Setup<TicketEditorValues>("read").SetResult(new TicketEditorValues("Old details."));
        var cut = RenderEdit();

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
        var cut = RenderEdit();

        cut.Find(Cancel).Click();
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
        var cut = RenderEdit();
        cut.Find(Cancel).Click();
        cut.WaitForAssertion(() => cut.FindAll("#activityPanel form").ShouldBeEmpty());

        cut.Find("#activityButtonsPanel button[data-ticket-activity='AddComment']").Click();
        cut.WaitForElement("#activityPanel form");
        cut.Find(Cancel).Click();

        cut.WaitForAssertion(() => _editor.VerifyInvoke("stopComment", 2));
        _editor.VerifyInvoke("stop", 1);
    }

    /// <summary>
    /// Edit sent while its first editor still starts is posted when both editors can be read, with what they hold. The bare text area of an
    /// HTML ticket's details does not show meanwhile.
    /// </summary>
    [Fact]
    [Trait("Item", "P-013")]
    public void Edit_sent_while_its_editors_start_is_posted_once_they_are_there()
    {
        _api.GetActivityFormAsync(4, "EditTicketInfo", Arg.Any<CancellationToken>()).Returns(Form(HelpDesk() with { IsHtml = true }));
        var start = _editor.SetupVoid("start", _ => true);
        _editor.Setup<TicketEditorValues>("read").SetResult(new TicketEditorValues("New details."));
        var cut = RenderEdit();

        cut.Find("#activityPanel #wmd-input-ticketDetails").HasAttribute("hidden").ShouldBeTrue();
        cut.Find("#activityPanel form").Submit();
        _editor.VerifyNotInvoke("readComment");
        _editor.VerifyNotInvoke("read");
        start.SetVoidResult();

        cut.WaitForAssertion(() => cut.FindAll("#activityPanel form").ShouldBeEmpty());
        _api.Received(1).PerformActivityAsync(
            4, "EditTicketInfo", Arg.Is<TicketActivityValues>(values => values.Comment == "Updated." && values.Edit!.Details == "New details."), Arg.Any<CancellationToken>());
    }

    /// <summary>The dates and the durations nobody touched go back letter for letter as the form showed them, in each language, so none is listed as a change.</summary>
    [Theory]
    [Trait("AC", "AC-16")]
    [Trait("AC", "AC-20")]
    [InlineData("en-US", "5/6/2027", "12/1/2026", "2.50")]
    [InlineData("de-DE", "06.05.2027", "01.12.2026", "2,50")]
    [InlineData("pt-BR", "06/05/2027", "01/12/2026", "2,50")]
    public void What_nobody_touched_goes_back_as_it_was_shown(string culture, string dueDate, string resolutionDate, string duration)
    {
        UseCulture(culture);
        _api.GetActivityFormAsync(4, "EditTicketInfo", Arg.Any<CancellationToken>()).Returns(
            Form(HelpDesk() with { DueDate = dueDate, ResolutionDate = resolutionDate, EstimatedDuration = duration }));
        var sent = Sent();
        var cut = RenderEdit();
        cut.WaitForAssertion(() => (cut.Shown("#DueDate"), cut.Shown("#ResolutionDate"), cut.Shown("#EstimatedDuration")).ShouldBe((dueDate, resolutionDate, duration)));

        cut.Find("#activityPanel #Title").Change("Printer jams");
        cut.Find("#activityPanel form").Submit();

        cut.WaitForAssertion(() => sent.Select(edit => $"{edit.DueDate}|{edit.TargetDate}|{edit.ResolutionDate}|{edit.EstimatedDuration}|{edit.ActualDuration}|{edit.TagList}")
            .ShouldBe([$"{dueDate}||{resolutionDate}|{duration}||test,moretest"]));
    }

    /// <summary>
    /// Text that is no date is refused at its field, when it is typed and when the form is sent, and nothing is sent (DEV-61); corrected, the
    /// message goes and the day is sent.
    /// </summary>
    [Theory]
    [Trait("AC", "AC-16")]
    [Trait("Deviation", "DEV-61")]
    [InlineData("en-US", "#DueDate", "tomorrow", "Due Date is not a valid date.", "12/24/2026")]
    [InlineData("de-DE", "#TargetDate", "31.02.2027", "Zieldatum ist kein gültiges Datum.", "24.12.2026")]
    [InlineData("pt-BR", "#ResolutionDate", "12/24/2026", "Data de resolução não é uma data válida.", "24/12/2026")]
    public void Text_that_is_no_date_is_refused_at_its_field(string culture, string field, string typed, string message, string corrected)
    {
        UseCulture(culture);
        _api.GetActivityFormAsync(4, "EditTicketInfo", Arg.Any<CancellationToken>()).Returns(Form(HelpDesk() with { DueDate = string.Empty }));
        var sent = Sent();
        var cut = RenderEdit();

        cut.Find($"#activityPanel {field}").Change(typed);
        cut.WaitForAssertion(() => cut.Texts(Messages).ShouldBe([message]));
        cut.Find("#activityPanel form").Submit();

        cut.WaitForAssertion(() => cut.Texts($"#activityPanel {field}-error").ShouldBe([message]));
        cut.Shown(field).ShouldBe(typed);
        sent.ShouldBeEmpty();

        cut.Find($"#activityPanel {field}").Change(corrected);
        cut.WaitForAssertion(() => cut.Texts(Messages).ShouldBeEmpty());
        cut.Find("#activityPanel form").Submit();

        cut.WaitForAssertion(() => sent.Select(edit => $"{edit.DueDate}{edit.TargetDate}{edit.ResolutionDate}").ShouldBe([corrected]));
    }

    /// <summary>The calendar's Today and Clear write into Edit's dates; the day the ticket has, written another way, is the date shown and no change.</summary>
    [Fact]
    [Trait("AC", "AC-16")]
    public void The_calendar_writes_today_and_clears_and_the_same_day_is_no_change()
    {
        _api.GetActivityFormAsync(4, "EditTicketInfo", Arg.Any<CancellationToken>()).Returns(Form(HelpDesk() with { ResolutionDate = "12/2/2026" }));
        var sent = Sent();
        var cut = RenderEdit();

        cut.Find("#activityPanel #DueDate").Change("12/01/2026");
        cut.Find("#activityPanel [data-date]:has(#TargetDate) button").Click();
        cut.WaitForElement("[data-date-today]").Click();
        cut.WaitForAssertion(() => cut.FindAll("[data-date-today]").ShouldBeEmpty());
        cut.Find("#activityPanel [data-date]:has(#ResolutionDate) button").Click();
        cut.WaitForElement("[data-date-clear]").Click();
        cut.Find("#activityPanel form").Submit();

        var today = DateTime.Today.ToString("MM/dd/yyyy", System.Globalization.CultureInfo.InvariantCulture);
        cut.WaitForAssertion(() => sent.Select(edit => $"{edit.DueDate}|{edit.TargetDate}|{edit.ResolutionDate}").ShouldBe([$"12/1/2026|{today}|"]));
    }

    /// <summary>Edit's tags are suggested by the API's tag list, and sent in the order they are moved to.</summary>
    [Fact]
    [Trait("AC", "AC-17")]
    [Trait("AC", "AC-20")]
    public void The_tags_of_edit_are_suggested_and_sent_in_their_order()
    {
        _api.GetActivityFormAsync(4, "EditTicketInfo", Arg.Any<CancellationToken>()).Returns(Form(HelpDesk()));
        _lists.GetTagListAsync("pr", Arg.Any<CancellationToken>()).Returns([new TagSuggestionDto("printer", "printer")]);
        var sent = Sent();
        var cut = RenderEdit();

        cut.Find(TagField).Input("pr");
        cut.WaitForElement("#activityPanel #ticketTags-list [role=option]").Click();
        cut.WaitForAssertion(() => cut.Texts(Tags).ShouldBe(["test", "moretest", "printer"]));
        cut.Press(TagField, "Alt+ArrowLeft");
        cut.Find("#activityPanel form").Submit();

        cut.WaitForAssertion(() => sent.Select(edit => edit.TagList).ShouldBe(["test,printer,moretest"]));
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

    private static void UseCulture(string culture)
    {
        System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo(culture);
        System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo(culture);
    }

    /// <summary>The ticket's page in the application's frame, which holds the lists' choices, with Edit opened.</summary>
    private IRenderedComponent<AppFrame> RenderEdit()
    {
        var cut = RenderInLayout(builder =>
        {
            builder.OpenComponent<TicketPage>(0);
            builder.AddAttribute(1, nameof(TicketPage.TicketId), (int?)4);
            builder.CloseComponent();
        });
        cut.WaitForElement("#activityButtonsPanel button[data-ticket-activity='EditTicketInfo']").Click();
        cut.WaitForAssertion(() => cut.FindAll("#activityPanel [data-activity-form]").Count.ShouldBe(1));
        return cut;
    }

    /// <summary>What Edit sends, taken as it is sent.</summary>
    private List<TicketEditValues> Sent()
    {
        _editor.Setup<TicketEditorValues>("read").SetResult(new TicketEditorValues("Old details."));
        var sent = new List<TicketEditValues>();
        _api.PerformActivityAsync(4, "EditTicketInfo", Arg.Do<TicketActivityValues>(values => sent.Add(values.Edit!)), Arg.Any<CancellationToken>()).Returns(Task.CompletedTask); // Edit always sends its values
        return sent;
    }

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
