using System.Net;
using System.Text;
using Bunit;
using Bunit.TestDoubles;
using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client;
using Deskizr.Host.TicketDesk.Client.Layout;
using Deskizr.Host.TicketDesk.Client.Tickets;
using Deskizr.Host.TicketDesk.Client.Tickets.Pages;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Refit;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// P-011 and slices 10a and 10b of the spec DesignSystem: the new ticket page in the application's frame, rendered with bUnit on the client's real
/// registrations (BR-13), only the API clients and the browser (the editors' script, MudBlazor's) faked: the in-process twin of <c>NewTicketParityTests</c> for what the page does (<c>Views/Ticket/New.cshtml</c>,
/// <c>Scripts/ticketdesk/ticket-details.js</c> and <c>ticket-tags.js</c>).
/// </summary>
public sealed class TicketDeskNewTicketPageTests : DesignSystemContext
{
    private const string Module = "./js/ticket-editor.js";

    private const string Labels = "main form label";

    private const string TagField = "main #ticketTags";

    private const string Tags = "main [data-tag]";

    private const string Suggestions = "main #ticketTags-list [role=option]";

    private const string Messages = "main [id$=-error], main .validation-message";

    private const string Refusals = "main [data-refusal]";

    private const string FilesNotice = "main form [data-files-notice]";

    private readonly ITicketApi _api = Substitute.For<ITicketApi>();

    private readonly ITicketsApi _lists = Substitute.For<ITicketsApi>();

    private readonly BunitJSModuleInterop _editor;

    public TicketDeskNewTicketPageTests()
    {
        UseCulture("en-US");
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        Services.AddFakeAuthApi();
        AddFakeSetupApi(ReadyDatabase);
        AddFakeProjectMenuApi();
        Services.RemoveAll<ITicketApi>();
        Services.AddSingleton(_api);
        Services.RemoveAll<ITicketsApi>();
        Services.AddSingleton(_lists);
        JSInterop.Mode = JSRuntimeMode.Loose;
        _editor = JSInterop.SetupModule(Module);
        _editor.Mode = JSRuntimeMode.Loose;
        _api.GetNewTicketFormAsync(Arg.Any<CancellationToken>()).Returns(Form());
    }

    [Fact]
    [Trait("Item", "P-011")]
    [Trait("AC", "AC-16")]
    public void The_page_shows_the_fields_the_form_allows_and_starts_the_editors()
    {
        var cut = RenderPage();

        cut.WaitForAssertion(() => cut.Texts("main [data-dv=page-header] h1").ShouldBe(["Create new ticket"]));
        cut.Texts(Labels).ShouldBe(
            ["Project", "Title", "Type", "Category", "Priority", "Affects Customer", "Due Date", "Target Date", "Resolution Date", "Estimated Duration", "Actual Duration", "Tags", "Details", "Owner", "Assigned To", "Files"]);
        (cut.Shown("#ProjectId"), cut.Shown("#TicketType"), cut.Shown("#Category"), cut.Shown("#Priority"), cut.Shown("#Owner"), cut.Shown("#AssignedTo"))
            .ShouldBe(("-- select --", "-- select --", "-- select --", "-- select --", "HelpDesk User", "-- unassigned --"));
        cut.Options("#ProjectId").ShouldBe(["-- select --", "Default", "NullSoft"]);
        cut.Options("#TicketType").ShouldBe(["-- select --", "Problem", "Question"]);
        cut.Options("#Category").ShouldBe(["-- select --", "Software"]);
        cut.Options("#Priority").ShouldBe(["-- select --", "High", "Low"]);
        cut.Options("#Owner").ShouldBe(["Admin User", "HelpDesk User"]);
        cut.Options("#AssignedTo").ShouldBe(["-- unassigned --", "Admin User"]);
        cut.Find("#Title").GetAttribute("placeholder").ShouldBe("Ticket title");
        cut.FindAll("#ticketTags").Count.ShouldBe(1);
        cut.FindAll("#wmd-input-ticketDetails").Count.ShouldBe(1);
        cut.FindAll("#wmd-button-bar-ticketDetails").ShouldBeEmpty();
        cut.Texts(FilesNotice).ShouldBe(["TicketDesk is running demo mode. Attachment Uploads are disabled. To turn off demo mode, please change the setting in application configuration."]);
        cut.FindAll("[data-files]").ShouldBeEmpty();
        cut.Texts("main button[type=submit]").ShouldBe(["Create"]);
        Links(cut, "main [data-dv=form-actions] a").ShouldBe(["Back to List /ticket"]);
        _editor.VerifyInvoke("start").Arguments.Take(2).ShouldBe([true, false]); // the form holds its tags itself
        _editor.VerifyInvoke("start").Arguments[4].ShouldBe(false);
    }

    [Fact]
    [Trait("Item", "P-011")]
    public void An_internal_user_with_one_project_and_the_markdown_editor_gets_only_what_is_allowed()
    {
        _api.GetNewTicketFormAsync(Arg.Any<CancellationToken>()).Returns(Form() with
        {
            IsHtml = false,
            IsMultiProject = false,
            ProjectId = 1,
            Projects = [new(1, "Default")],
            Priorities = null,
            AllowEditTags = false,
            Owners = null,
            AssignedUsers = null,
            DemoMode = false,
        });

        var cut = RenderPage();

        cut.WaitForAssertion(() => cut.Texts(Labels).ShouldBe(
            ["Title", "Type", "Category", "Affects Customer", "Due Date", "Target Date", "Resolution Date", "Estimated Duration", "Actual Duration", "Details", "Files"]));
        cut.FindAll("#ProjectId, #Priority, #Owner, #AssignedTo, #ticketTags, main form [data-files-notice]").ShouldBeEmpty();
        cut.FindAll("#wmd-button-bar-ticketDetails").Count.ShouldBe(1);
        cut.Texts("main [data-text-editor] [role=tab]").ShouldBe(["Edit", "Preview"]);
        cut.FindAll("main form [data-toggle], main form [data-old-part]").ShouldBeEmpty(); // nothing of Bootstrap's
        cut.Texts("main [data-files] [data-file-choose]").ShouldBe(["Drop attachments here, or click to select files."]);
        _editor.VerifyInvoke("start").Arguments.Take(2).ShouldBe([false, false]);
    }

    [Fact]
    [Trait("Item", "P-011")]
    public void Create_on_an_empty_form_shows_the_messages_and_sends_nothing()
    {
        _editor.Setup<TicketEditorValues>("read").SetResult(new TicketEditorValues(string.Empty, string.Empty, string.Empty, string.Empty, string.Empty));
        var cut = RenderPage();
        cut.WaitForAssertion(() => cut.FindAll("#Title").Count.ShouldBe(1));

        cut.Find("#Title").Change(new string('x', 501));
        cut.Find("#EstimatedDuration").Change("abc");
        cut.Find("main form").Submit();

        cut.WaitForAssertion(() => cut.Texts(Messages).ShouldBe(
            ["The Project field is required.", "The field Title must be a string with a maximum length of 500.", "The Type field is required.", "The Category field is required.", "The field Estimated Duration must be a number.", "This field is required."]));
        _api.DidNotReceiveWithAnyArgs().CreateTicketAsync(default!, default);
    }

    [Fact]
    [Trait("Item", "P-011")]
    [Trait("AC", "AC-16")]
    public void Create_sends_the_form_with_the_editors_values_and_opens_the_ticket()
    {
        _editor.Setup<TicketEditorValues>("read").SetResult(new TicketEditorValues("<p>It smokes</p>", "ignored", "ignored", "ignored", "ignored"));
        NewTicket? sent = null;
        _api.CreateTicketAsync(Arg.Do<NewTicket>(ticket => sent = ticket), Arg.Any<CancellationToken>()).Returns(new CreatedTicketDto(42));
        var navigation = Services.GetRequiredService<BunitNavigationManager>();
        var cut = RenderPage();
        cut.WaitForAssertion(() => cut.FindAll("#Title").Count.ShouldBe(1));

        cut.Choose("#ProjectId", "NullSoft");
        cut.Find("#Title").Change("Printer on fire");
        cut.Choose("#TicketType", "Problem");
        cut.Choose("#Category", "Software");
        cut.Choose("#Priority", "High");
        cut.Find("#affectsCustomer").Change(true);
        cut.Find("#DueDate").Change("12/24/2026");
        cut.Find("#ResolutionDate").Change("1/2/2027");
        cut.Find("#EstimatedDuration").Change("2");
        cut.Find(TagField).Input("printer,fire,");
        cut.Choose("#Owner", "Admin User");
        cut.Choose("#AssignedTo", "Admin User");
        cut.Find("main form").Submit();

        cut.WaitForAssertion(() => navigation.Uri.ShouldBe("http://localhost/ticket/42"));
        sent.ShouldBe(new NewTicket
        {
            ProjectId = 2,
            Title = "Printer on fire",
            TicketType = "Problem",
            Category = "Software",
            Priority = "High",
            AffectsCustomer = true,
            DueDate = "12/24/2026",
            TargetDate = string.Empty,
            ResolutionDate = "01/02/2027",
            EstimatedDuration = "2",
            TagList = "printer,fire",
            Details = "<p>It smokes</p>",
            IsHtml = true,
            Owner = "admin",
            AssignedTo = "admin",
        });
    }

    /// <summary>
    /// The page's own check of a duration follows the visitor's language, as the API reads it (DEV-54): what it takes is sent as typed, what
    /// it refuses shows the message and is not sent.
    /// </summary>
    [Theory]
    [Trait("Item", "P-011")]
    [Trait("Deviation", "DEV-54")]
    [InlineData("en-US", "2.5", "sent 2.5")]
    [InlineData("en-US", "2,5", "The field Estimated Duration must be a number.")]
    [InlineData("en-US", "1.250", "sent 1.250")]
    [InlineData("en-US", "1,250", "The field Estimated Duration must be a number.")]
    [InlineData("de-DE", "2.5", "The field Geschätzte Bearbeitungsdauer must be a number.")]
    [InlineData("de-DE", "2,5", "sent 2,5")]
    [InlineData("de-DE", "1.250", "The field Geschätzte Bearbeitungsdauer must be a number.")]
    [InlineData("de-DE", "1,250", "sent 1,250")]
    [InlineData("pt-BR", "2.5", "The field Duração estimada must be a number.")]
    [InlineData("pt-BR", "2,5", "sent 2,5")]
    [InlineData("pt-BR", "1.250", "The field Duração estimada must be a number.")]
    [InlineData("pt-BR", "1,250", "sent 1,250")]
    public void The_page_checks_a_duration_in_the_visitor_s_language(string culture, string typed, string expected)
    {
        UseCulture(culture);
        _editor.Setup<TicketEditorValues>("read").SetResult(new TicketEditorValues("<p>It smokes</p>", string.Empty, string.Empty, string.Empty, string.Empty));
        var sent = new List<string>();
        _api.CreateTicketAsync(Arg.Do<NewTicket>(ticket => sent.Add($"sent {ticket.EstimatedDuration}")), Arg.Any<CancellationToken>()).Returns(new CreatedTicketDto(42));
        var cut = RenderPage();
        cut.WaitForAssertion(() => cut.FindAll("#Title").Count.ShouldBe(1));
        cut.Choose("#ProjectId", "NullSoft");
        cut.Find("#Title").Change("Printer on fire");
        cut.Choose("#TicketType", "Problem");
        cut.Choose("#Category", "Software");

        cut.Find("#EstimatedDuration").Change(typed);
        cut.Find("main form").Submit();

        cut.WaitForAssertion(() => sent.Concat(cut.Texts(Messages)).ShouldBe([expected]));
    }

    /// <summary>
    /// Text that is no date is refused at its field, when it is typed and when the form is sent, and nothing is sent (DEV-61); corrected, the
    /// message goes and the day is sent. A time, a day that does not exist and the other languages' order are no dates.
    /// </summary>
    [Theory]
    [Trait("AC", "AC-16")]
    [Trait("Deviation", "DEV-61")]
    [InlineData("en-US", "#DueDate", "tomorrow", "Due Date is not a valid date.", "12/24/2026")]
    [InlineData("en-US", "#TargetDate", "24.12.2026", "Target Date is not a valid date.", "12/24/2026")]
    [InlineData("en-US", "#ResolutionDate", "10:30", "Resolution Date is not a valid date.", "12/24/2026")]
    [InlineData("de-DE", "#TargetDate", "31.02.2027", "Zieldatum ist kein gültiges Datum.", "24.12.2026")]
    [InlineData("pt-BR", "#TargetDate", "12/24/2026", "Data-alvo não é uma data válida.", "24/12/2026")]
    public void Text_that_is_no_date_is_refused_at_its_field(string culture, string field, string typed, string message, string corrected)
    {
        UseCulture(culture);
        _editor.Setup<TicketEditorValues>("read").SetResult(new TicketEditorValues("<p>It smokes</p>", string.Empty, null, null, null));
        NewTicket? sent = null;
        _api.CreateTicketAsync(Arg.Do<NewTicket>(ticket => sent = ticket), Arg.Any<CancellationToken>()).Returns(new CreatedTicketDto(42));
        var cut = RenderFilledForm();

        cut.Find(field).Change(typed);
        cut.WaitForAssertion(() => cut.Texts(Messages).ShouldBe([message]));
        cut.Find("main form").Submit();

        cut.WaitForAssertion(() => cut.Texts($"{field}-error").ShouldBe([message]));
        cut.Shown(field).ShouldBe(typed);
        sent.ShouldBeNull();

        cut.Find(field).Change(corrected);
        cut.WaitForAssertion(() => cut.Texts(Messages).ShouldBeEmpty());
        cut.Find("main form").Submit();

        cut.WaitForAssertion(() => $"{sent?.DueDate}{sent?.TargetDate}{sent?.ResolutionDate}".ShouldBe(corrected));
    }

    /// <summary>The calendar's Today writes today in the chosen language and Clear empties the field; its words are in that language.</summary>
    [Theory]
    [Trait("AC", "AC-16")]
    [Trait("AC", "AC-6")]
    [InlineData("en-US", "Today|Clear", "MM/dd/yyyy", "Open calendar: Due Date")]
    [InlineData("de-DE", "Heute|Leeren", "dd.MM.yyyy", "Kalender öffnen: Fällikgeitsdatum")]
    [InlineData("pt-BR", "Hoje|Limpar", "dd/MM/yyyy", "Abrir calendário: Data de Vencimento")]
    public void The_calendar_writes_today_and_clears(string culture, string words, string format, string open)
    {
        UseCulture(culture);
        var cut = RenderPage();
        cut.WaitForAssertion(() => cut.FindAll("#DueDate").Count.ShouldBe(1));
        cut.Find("main [data-date]:has(#DueDate) button").GetAttribute("aria-label").ShouldBe(open);

        cut.Find("main [data-date]:has(#DueDate) button").Click();
        cut.WaitForAssertion(() => string.Join('|', cut.Texts("[data-date-today], [data-date-clear]")).ShouldBe(words));
        cut.Find("[data-date-today]").Click();
        cut.WaitForAssertion(() => cut.Shown("#DueDate").ShouldBe(DateTime.Today.ToString(format, System.Globalization.CultureInfo.InvariantCulture)));

        cut.Find("main [data-date]:has(#DueDate) button").Click();
        cut.WaitForElement("[data-date-clear]").Click();

        cut.WaitForAssertion(() => cut.Shown("#DueDate").ShouldBeNullOrEmpty());
    }

    /// <summary>
    /// The form with its tags added by a comma, a space and a suggestion, one removed and one moved with the keyboard: the request holds them
    /// in the order shown. A tag given twice stays one, and a blank one is none.
    /// </summary>
    [Fact]
    [Trait("AC", "AC-17")]
    [Trait("Deviation", "DEV-60")]
    public void The_tags_are_sent_in_the_order_they_are_given_and_moved_to()
    {
        _editor.Setup<TicketEditorValues>("read").SetResult(new TicketEditorValues("<p>It smokes</p>", string.Empty, null, null, null));
        _lists.GetTagListAsync("mo", Arg.Any<CancellationToken>()).Returns([new TagSuggestionDto("monitor", "monitor"), new TagSuggestionDto("moretest", "moretest")]);
        NewTicket? sent = null;
        _api.CreateTicketAsync(Arg.Do<NewTicket>(ticket => sent = ticket), Arg.Any<CancellationToken>()).Returns(new CreatedTicketDto(42));
        var cut = RenderFilledForm();

        cut.Find(TagField).Input("printer,");
        cut.Find(TagField).Input("fire ");
        cut.Find(TagField).Input(" , printer,");
        cut.Find(TagField).Input("mo");
        cut.WaitForAssertion(() => cut.Texts(Suggestions).ShouldBe(["monitor", "moretest"]));
        cut.FindAll(Suggestions)[1].Click();
        cut.WaitForAssertion(() => cut.Texts(Tags).ShouldBe(["printer", "fire", "moretest"]));
        cut.FindAll($"{Tags} button")[1].Click();
        cut.WaitForAssertion(() => cut.Texts(Tags).ShouldBe(["printer", "moretest"]));
        cut.FindAll($"{Tags} button")[1].KeyDown(new KeyboardEventArgs { Key = "ArrowLeft", AltKey = true });
        cut.WaitForAssertion(() => cut.Texts(Tags).ShouldBe(["moretest", "printer"]));
        cut.Find("main form").Submit();

        cut.WaitForAssertion(() => sent?.TagList.ShouldBe("moretest,printer"));
    }

    /// <summary>The keys of the tag field, each on the tags one, two and three, with "mo" suggesting monitor and moretest where it is typed.</summary>
    [Theory]
    [Trait("AC", "AC-17")]
    [Trait("Deviation", "DEV-60")]
    [InlineData("", "Backspace", "one two")]
    [InlineData("x", "Backspace", "one two three")]
    [InlineData("four", "Enter", "one two three four")]
    [InlineData("mo", "Enter", "one two three mo")]
    [InlineData("mo", "ArrowDown Enter", "one two three monitor")]
    [InlineData("mo", "ArrowDown ArrowDown Enter", "one two three moretest")]
    [InlineData("mo", "ArrowDown ArrowDown ArrowDown Enter", "one two three moretest")]
    [InlineData("mo", "ArrowDown ArrowUp Enter", "one two three mo")]
    [InlineData("mo", "ArrowDown Escape Enter", "one two three mo")]
    [InlineData("mo", "Escape ArrowDown ArrowDown Enter", "one two three monitor")]
    [InlineData("", "Alt+ArrowLeft", "one three two")]
    [InlineData("x", "Alt+ArrowLeft", "one two three")]
    public void The_tag_field_answers_the_keyboard(string typed, string keys, string expected)
    {
        _lists.GetTagListAsync("mo", Arg.Any<CancellationToken>()).Returns([new TagSuggestionDto("monitor", "monitor"), new TagSuggestionDto("moretest", "moretest")]);
        var cut = RenderTags("one,two,three,");

        cut.Find(TagField).Input(typed);
        cut.Press(TagField, keys.Split(' '));

        cut.WaitForAssertion(() => string.Join(' ', cut.Texts(Tags)).ShouldBe(expected));
    }

    /// <summary>Alt with an arrow moves the tag that has the focus by one place, and not beyond the first or the last; without Alt nothing moves. Its new place is read out.</summary>
    [Theory]
    [Trait("AC", "AC-17")]
    [Trait("Deviation", "DEV-60")]
    [InlineData("en-US", 0, "ArrowRight", true, "two one three", "one: place 2 of 3")]
    [InlineData("de-DE", 2, "ArrowLeft", true, "one three two", "three: Platz 2 von 3")]
    [InlineData("pt-BR", 1, "ArrowRight", true, "one three two", "two: posição 3 de 3")]
    [InlineData("en-US", 0, "ArrowLeft", true, "one two three", "")]
    [InlineData("en-US", 2, "ArrowRight", true, "one two three", "")]
    [InlineData("en-US", 1, "ArrowRight", false, "one two three", "")]
    public void Alt_with_an_arrow_moves_a_tag(string culture, int tag, string key, bool alt, string expected, string readOut)
    {
        UseCulture(culture);
        var cut = RenderTags("one,two,three,");

        cut.FindAll($"{Tags} button")[tag].KeyDown(new KeyboardEventArgs { Key = key, AltKey = alt });

        cut.WaitForAssertion(() => string.Join(' ', cut.Texts(Tags)).ShouldBe(expected));
        cut.Texts("main #ticketTags-field [role=status]").ShouldBe([readOut]);
    }

    /// <summary>
    /// The suggestions are asked from two characters on, without the tags the ticket has already; an answer that comes after more was typed is
    /// dropped, and a list that fails suggests nothing.
    /// </summary>
    [Fact]
    [Trait("AC", "AC-17")]
    public void The_suggestions_are_those_of_what_stands_in_the_field()
    {
        var late = new TaskCompletionSource<TagSuggestionDto[]>();
        _lists.GetTagListAsync("pr", Arg.Any<CancellationToken>()).Returns(late.Task);
        _lists.GetTagListAsync("pri", Arg.Any<CancellationToken>()).Returns([new TagSuggestionDto("printer", "printer"), new TagSuggestionDto("prism", "prism")]);
        _lists.GetTagListAsync("down", Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException("down"));
        var cut = RenderTags("printer,");

        cut.Find(TagField).Input("p");
        cut.Find(TagField).Input("pr");
        cut.Find(TagField).Input("pri");
        cut.WaitForAssertion(() => cut.Texts(Suggestions).ShouldBe(["prism"]));
        late.SetResult([new TagSuggestionDto("proxy", "proxy")]);
        cut.WaitForAssertion(() => cut.Texts(Suggestions).ShouldBe(["prism"]));

        cut.Find(TagField).Input("down");

        cut.WaitForAssertion(() => cut.FindAll(Suggestions).ShouldBeEmpty());
        _lists.DidNotReceive().GetTagListAsync("p", Arg.Any<CancellationToken>());
    }

    /// <summary>Text that no comma, space or Enter ended is no tag: it goes from the field when the field is left, as in the old picker.</summary>
    [Fact]
    [Trait("AC", "AC-17")]
    public void Text_left_in_the_field_is_no_tag()
    {
        var cut = RenderTags("one,");

        cut.Find(TagField).Input("half");
        cut.Find(TagField).Blur();

        cut.WaitForAssertion(() => cut.Shown("#ticketTags").ShouldBeNullOrEmpty());
        cut.Texts(Tags).ShouldBe(["one"]);
    }

    /// <summary>The tags together are at most 100 characters, as the API has it: more are refused at the field and not sent.</summary>
    [Fact]
    [Trait("AC", "AC-17")]
    public void Tags_over_100_characters_are_refused_at_their_field()
    {
        _editor.Setup<TicketEditorValues>("read").SetResult(new TicketEditorValues("<p>It smokes</p>", string.Empty, null, null, null));
        var cut = RenderFilledForm();

        cut.Find(TagField).Input(new string('a', 60) + "," + new string('b', 40) + ",");
        cut.Find("main form").Submit();

        cut.WaitForAssertion(() => cut.Texts(Messages).ShouldBe(["The field Tags must be a string with a maximum length of 100."]));
        _api.DidNotReceiveWithAnyArgs().CreateTicketAsync(default!, default);
    }

    /// <summary>The words of the tag field are in the chosen language, and a tag's markup is shown as text (AC-14's rule for a tag).</summary>
    [Theory]
    [Trait("AC", "AC-6")]
    [Trait("AC", "AC-17")]
    [InlineData("en-US", "Remove <b>x</b>", "A comma or a space ends a tag.")]
    [InlineData("de-DE", "<b>x</b> entfernen", "Ein Komma oder ein Leerzeichen beendet ein Tag.")]
    [InlineData("pt-BR", "Remover <b>x</b>", "Uma vírgula ou um espaço encerra uma tag.")]
    public void The_words_of_the_tag_field_are_in_the_chosen_language(string culture, string remove, string hint)
    {
        UseCulture(culture);

        var cut = RenderTags("<b>x</b>,");

        cut.Texts(Tags).ShouldBe(["<b>x</b>"]);
        cut.Find($"{Tags} button").GetAttribute("aria-label").ShouldBe(remove);
        cut.Texts("main #ticketTags-hint").ShouldHaveSingleItem().ShouldStartWith(hint);
    }

    /// <summary>A second visit of the page starts without the tags of the first.</summary>
    [Fact]
    [Trait("AC", "AC-17")]
    public async Task A_new_visit_starts_without_tags()
    {
        var viewModel = Services.GetRequiredService<INewTicketViewModel>();
        await viewModel.LoadAsync(CancellationToken.None);
        viewModel.Tags = ["printer"];

        await viewModel.LoadAsync(CancellationToken.None);

        viewModel.Tags.ShouldBeEmpty();
    }

    /// <summary>Without the tags, the owner and the assignee on the form, none is sent: the API takes the user as the owner.</summary>
    [Fact]
    [Trait("Item", "P-011")]
    public void What_the_form_does_not_show_is_not_sent()
    {
        _api.GetNewTicketFormAsync(Arg.Any<CancellationToken>()).Returns(Form() with { IsMultiProject = false, ProjectId = 1, AllowEditTags = false, Owners = null, AssignedUsers = null, Priorities = null });
        _editor.Setup<TicketEditorValues>("read").SetResult(new TicketEditorValues("Stuck", "ignored", string.Empty, string.Empty, string.Empty));
        NewTicket? sent = null;
        _api.CreateTicketAsync(Arg.Do<NewTicket>(ticket => sent = ticket), Arg.Any<CancellationToken>()).Returns(new CreatedTicketDto(7));
        var cut = RenderPage();
        cut.WaitForAssertion(() => cut.FindAll("#Title").Count.ShouldBe(1));

        cut.Find("#Title").Change("Mouse");
        cut.Choose("#TicketType", "Question");
        cut.Choose("#Category", "Software");
        cut.Find("main form").Submit();

        cut.WaitForAssertion(() => sent.ShouldNotBeNull());
        (sent!.ProjectId, sent.TagList, sent.Owner, sent.AssignedTo, sent.Priority).ShouldBe((1, (string?)null, (string?)null, (string?)null, (string?)null));
    }

    [Fact]
    [Trait("Item", "P-011")]
    public async Task The_apis_refusal_shows_each_message_at_its_field()
    {
        _editor.Setup<TicketEditorValues>("read").SetResult(new TicketEditorValues("<p><br></p>", string.Empty, string.Empty, string.Empty, string.Empty));
        _api.CreateTicketAsync(Arg.Any<NewTicket>(), Arg.Any<CancellationToken>()).ThrowsAsync(await RefusedAsync());
        var navigation = Services.GetRequiredService<BunitNavigationManager>();
        var cut = RenderPage();
        cut.WaitForAssertion(() => cut.FindAll("#Title").Count.ShouldBe(1));
        cut.Choose("#ProjectId", "Default");
        cut.Find("#Title").Change("x");
        cut.Choose("#TicketType", "Problem");
        cut.Choose("#Category", "Software");

        cut.Find("main form").Submit();

        cut.WaitForAssertion(() => cut.Texts(Messages).ShouldBe(["This field is required."]));
        cut.Texts(Refusals).ShouldBe(["Something else."]);
        navigation.Uri.ShouldBe("http://localhost/");
    }

    /// <summary>
    /// A second Create clears the API's earlier messages, the editors are started once whatever the renders, and nobody assigned is the
    /// empty choice (written after the code, for the mutation check).
    /// </summary>
    [Fact]
    [Trait("Item", "P-011")]
    public async Task A_second_create_clears_the_apis_earlier_messages_and_the_editors_start_once()
    {
        _editor.Setup<TicketEditorValues>("read").SetResult(new TicketEditorValues("<p><br></p>", string.Empty, string.Empty, string.Empty, string.Empty));
        var refusals = new Queue<ApiException>([await RefusedAsync(), await RefusedAsync("""{"":["Something else."]}""")]);
        _api.CreateTicketAsync(Arg.Any<NewTicket>(), Arg.Any<CancellationToken>()).Returns(_ => Task.FromException<CreatedTicketDto>(refusals.Dequeue()));
        var cut = RenderPage();
        cut.WaitForAssertion(() => cut.FindAll("#Title").Count.ShouldBe(1));
        cut.Shown("#AssignedTo").ShouldBe("-- unassigned --");
        cut.Choose("#ProjectId", "Default");
        cut.Find("#Title").Change("x");
        cut.Choose("#TicketType", "Problem");
        cut.Choose("#Category", "Software");
        cut.Find("main form").Submit();
        cut.WaitForAssertion(() => cut.Texts(Messages).ShouldBe(["This field is required."]));

        cut.Find("main form").Submit();

        cut.WaitForAssertion(() => cut.Texts(Messages).ShouldBeEmpty());
        cut.Texts(Refusals).ShouldBe(["Something else."]);
        _editor.VerifyInvoke("start", calledTimes: 1);
    }

    /// <summary>
    /// Create pressed while the editors still start, and pressed again, sends the form once, when the editors can be read: until then
    /// nothing is read and nothing is sent.
    /// </summary>
    [Fact]
    [Trait("Item", "P-011")]
    public void Create_pressed_twice_while_the_editors_start_sends_the_form_once_they_are_there()
    {
        var start = _editor.SetupVoid("start", _ => true);
        _editor.Setup<TicketEditorValues>("read").SetResult(new TicketEditorValues("It **smokes**", string.Empty, string.Empty, string.Empty, string.Empty));
        _api.CreateTicketAsync(Arg.Any<NewTicket>(), Arg.Any<CancellationToken>()).Returns(new CreatedTicketDto(42));
        var navigation = Services.GetRequiredService<BunitNavigationManager>();
        var cut = RenderFilledForm();

        cut.Find("main form").Submit();
        cut.Find("main form").Submit();
        _editor.VerifyNotInvoke("read");
        start.SetVoidResult();

        cut.WaitForAssertion(() => navigation.Uri.ShouldBe("http://localhost/ticket/42"));
        _api.Received(1).CreateTicketAsync(Arg.Is<NewTicket>(ticket => ticket.Title == "Printer on fire" && ticket.Details == "It **smokes**"), Arg.Any<CancellationToken>());
    }

    /// <summary>A page left while its Create still waits for the editors sends nothing afterwards.</summary>
    [Fact]
    [Trait("Item", "P-011")]
    public async Task A_page_left_while_create_waits_for_the_editors_sends_nothing()
    {
        var start = _editor.SetupVoid("start", _ => true);
        _editor.Setup<TicketEditorValues>("read").SetResult(new TicketEditorValues("It **smokes**", string.Empty, string.Empty, string.Empty, string.Empty));
        var cut = RenderFilledForm();

        cut.Find("main form").Submit();
        await DisposeComponentsAsync();
        start.SetVoidResult();

        _editor.VerifyNotInvoke("read");
        await _api.DidNotReceiveWithAnyArgs().CreateTicketAsync(default!, default);
    }

    /// <summary>When the page goes, the editors are taken off its elements (written after the code, for the mutation check).</summary>
    [Fact]
    [Trait("Item", "P-011")]
    public async Task Leaving_the_page_stops_the_editors()
    {
        var cut = RenderPage();
        cut.WaitForAssertion(() => _editor.VerifyInvoke("start"));

        await DisposeComponentsAsync();

        _editor.VerifyInvoke("stop");
    }

    [Fact]
    [Trait("Item", "P-011")]
    public void A_failure_of_the_api_shows_the_error_page()
    {
        _api.GetNewTicketFormAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException("down"));

        Should.Throw<InvalidOperationException>(() => Render<NewTicketPage>());
    }

    /// <summary>The page with these tags given.</summary>
    private IRenderedComponent<AppFrame> RenderTags(string typed)
    {
        var cut = RenderPage();
        cut.WaitForAssertion(() => cut.FindAll(TagField).Count.ShouldBe(1));
        cut.Find(TagField).Input(typed);
        cut.WaitForAssertion(() => string.Concat(cut.Texts(Tags).Select(tag => $"{tag},")).ShouldBe(typed));
        return cut;
    }

    /// <summary>The page with every required field chosen or typed but the details, which are the editor's.</summary>
    private IRenderedComponent<AppFrame> RenderFilledForm()
    {
        var cut = RenderPage();
        cut.WaitForAssertion(() => cut.FindAll("#Title").Count.ShouldBe(1));
        cut.Choose("#ProjectId", "NullSoft");
        cut.Find("#Title").Change("Printer on fire");
        cut.Choose("#TicketType", "Problem");
        cut.Choose("#Category", "Software");
        return cut;
    }

    private IRenderedComponent<AppFrame> RenderPage() =>
        RenderInLayout(builder =>
        {
            builder.OpenComponent<NewTicketPage>(0);
            builder.CloseComponent();
        });

    private static void UseCulture(string name)
    {
        System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo(name);
        System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo(name);
    }

    private static async Task<ApiException> RefusedAsync(string errors = """{"Details":["This field is required."],"":["Something else."]}""")
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://localhost:7028/api/ticket/new");
        using var response = new HttpResponseMessage(HttpStatusCode.BadRequest)
        {
            RequestMessage = request,
            Content = new StringContent($$"""{"title":"One or more validation errors occurred.","status":400,"errors":{{errors}}}""", Encoding.UTF8, "application/problem+json"),
        };
        return await ApiException.Create(request, HttpMethod.Post, response, RefitSettings.ForJsonContext(ApiJsonContext.Default));
    }

    private static NewTicketFormDto Form() => new(
        IsHtml: true,
        IsMultiProject: true,
        ProjectId: 0,
        Projects: [new(1, "Default"), new(2, "NullSoft")],
        TicketTypes: ["Problem", "Question"],
        Categories: ["Software"],
        Priorities: ["High", "Low"],
        AllowEditTags: true,
        Owners: [new("admin", "Admin User"), new("staff", "HelpDesk User")],
        Owner: "staff",
        AssignedUsers: [new("admin", "Admin User")],
        DemoMode: true);
}
