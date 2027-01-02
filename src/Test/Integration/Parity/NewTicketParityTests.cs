using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.Playwright;
using Shouldly;

namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// Roadmap item P-011: create a ticket. Original: <c>TicketDesk.Web.Client/Controllers/TicketController.cs:61-116, 171-193</c>,
/// <c>Views/Ticket/New.cshtml</c>, <c>Models/Extensions/TicketExtensions.cs:89-176</c>, <c>Scripts/ticketdesk/ticket-details.js</c> and
/// <c>ticket-tags.js</c>, and the new ticket's part of the domain's save (<c>TicketDesk.Domain/TdDomainContext.cs:355-392</c>). The form
/// post becomes a JSON request of the client page, the editors are kept through JavaScript interop (DEV-27), and the tags have a field of Deskizr's own, which answers the keyboard as the picker does (DEV-60). The demo
/// data: two projects (Default, NullSoft), the default editor summernote, internal users may edit tags only. Each test removes the
/// tickets it created, by their titles, with the same SQL on both.
/// </summary>
[Collection(ParityGroup.Name)]
public sealed class NewTicketParityTests(ParityFixture fixture) : IAsyncLifetime
{
    private const string DemoPassword = "123456";
    private const string Staff = "staff@example.com";
    private const string Regular = "user@example.com";
    private const string RegularUserId = "17f78f38-fa68-445f-90de-38896140db28";
    private const string AdminUserId = "64165817-9cb5-472f-8bfb-6a35ca54be6a";
    private const string StaffUserId = "72bdddfb-805a-4883-94b9-aa494f5f52dc";
    private const string TitlePrefix = "P011 ";

    private ParitySelectors S => fixture.Selectors;

    public Task InitializeAsync() => CleanUpAsync();

    public async Task DisposeAsync()
    {
        await fixture.ClosePagesAsync();
        await CleanUpAsync();
    }

    /// <summary>
    /// A help desk user gets every field: the project (two projects), the type, category and priority lists of the settings with
    /// <c>-- select --</c> first, the owner (every ticket user, the user selected) and the assigned user (the help desk, unassigned
    /// selected); the demo mode's notice in place of the upload area; Back to List goes to the ticket center.
    /// </summary>
    [Fact]
    [Trait("Item", "P-011")]
    public async Task A_help_desk_user_gets_every_field_of_the_form()
    {
        var page = await SignedInPageAsync(Staff);

        await page.GotoAsync("ticket/new");

        await Assertions.Expect(page.Locator(S.NewTicketHeading)).ToHaveTextAsync("Create new ticket");
        await Assertions.Expect(page.Locator(S.NewTicketLabels)).ToHaveTextAsync(
            ["Project", "Title", "Type", "Category", "Priority", "Affects Customer", "Due Date", "Target Date", "Resolution Date", "Estimated Duration", "Actual Duration", "Tags", "Details", "Owner", "Assigned To", "Files"]);
        await Assertions.Expect(await fixture.OpenChoicesAsync(page, S.NewTicketProject)).ToHaveTextAsync(["-- select --", "Default", "NullSoft"]);
        await fixture.CloseChoicesAsync(page);
        await fixture.ExpectChosenAsync(page, S.NewTicketProject, string.Empty, "-- select --");
        await Assertions.Expect(page.Locator(S.NewTicketTitle)).ToHaveAttributeAsync("placeholder", "Ticket title");
        await Assertions.Expect(await fixture.OpenChoicesAsync(page, S.NewTicketType)).ToHaveTextAsync(["-- select --", "Problem", "Question", "Request"]);
        await fixture.CloseChoicesAsync(page);
        await Assertions.Expect(await fixture.OpenChoicesAsync(page, S.NewTicketCategory)).ToHaveTextAsync(["-- select --", "Software", "Hardware", "Network"]);
        await fixture.CloseChoicesAsync(page);
        await Assertions.Expect(await fixture.OpenChoicesAsync(page, S.NewTicketPriority)).ToHaveTextAsync(["-- select --", "High", "Medium", "Low"]);
        await fixture.CloseChoicesAsync(page);
        await Assertions.Expect(await fixture.OpenChoicesAsync(page, S.NewTicketOwner)).ToHaveTextAsync(["Admin User", "HelpDesk User", "Regular User"]);
        await fixture.CloseChoicesAsync(page);
        await fixture.ExpectChosenAsync(page, S.NewTicketOwner, StaffUserId, "HelpDesk User");
        await Assertions.Expect(await fixture.OpenChoicesAsync(page, S.NewTicketAssignedTo)).ToHaveTextAsync(["-- unassigned --", "Admin User", "HelpDesk User"]);
        await fixture.CloseChoicesAsync(page);
        await fixture.ExpectChosenAsync(page, S.NewTicketAssignedTo, string.Empty, "-- unassigned --");
        await Assertions.Expect(page.Locator(S.NewTicketHtmlEditor)).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator(S.NewTicketFilesAlert)).ToHaveTextAsync(
            new Regex(@"^\s*TicketDesk is running demo mode\. Attachment Uploads are disabled\.\s+To turn off demo mode, please change the setting in application configuration\.\s*$"));
        await Assertions.Expect(page.Locator(S.NewTicketSubmit)).ToHaveTextAsync("Create");

        await page.Locator(S.NewTicketBackLink).ClickAsync();

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "tickets").ToString());
    }

    /// <summary>
    /// An internal user gets neither the priority, nor the owner, nor the assigned user, as the default permissions say
    /// (<c>TicketExtensions.AllowEditPriorityList</c>, <c>AllowSetOwner</c>, <c>AllowSetAssigned</c>); the tags stay
    /// (<c>AllowInternalUsersToEditTags</c>). The project the user selected in the project menu is the form's.
    /// </summary>
    [Fact]
    [Trait("Item", "P-011")]
    public async Task An_internal_user_gets_no_priority_owner_or_assigned_user_and_the_selected_project()
    {
        await ExecuteAsync(
            $"""
            UPDATE dbo.UserSettings SET SelectedProjectId = (SELECT ProjectId FROM dbo.Projects WHERE ProjectName = N'NullSoft') WHERE UserId = N'{RegularUserId}';
            IF @@ROWCOUNT = 0 INSERT INTO dbo.UserSettings (UserId, SelectedProjectId) SELECT N'{RegularUserId}', ProjectId FROM dbo.Projects WHERE ProjectName = N'NullSoft';
            """);
        var page = await SignedInPageAsync(Regular);

        await page.GotoAsync("ticket/new");

        await Assertions.Expect(page.Locator(S.NewTicketLabels)).ToHaveTextAsync(
            ["Project", "Title", "Type", "Category", "Affects Customer", "Due Date", "Target Date", "Resolution Date", "Estimated Duration", "Actual Duration", "Tags", "Details", "Files"]);
        await fixture.ExpectChosenAsync(page, S.NewTicketProject, await ProjectIdAsync("NullSoft"), "NullSoft");
        await Assertions.Expect(page.Locator(S.NewTicketPriority)).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator(S.NewTicketOwner)).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator(S.NewTicketAssignedTo)).ToHaveCountAsync(0);
    }

    /// <summary>
    /// Create on an empty form saves nothing and shows the required fields' messages; a title over 500 characters and durations that are
    /// no numbers are refused with theirs (the data annotations of <c>TicketDesk.Domain/Model/Ticket.cs</c>, the Details check of
    /// <c>TicketController.cs:87-94</c>).
    /// </summary>
    [Fact]
    [Trait("Item", "P-011")]
    public async Task The_form_refuses_what_is_missing_or_not_valid_with_its_messages()
    {
        var page = await SignedInPageAsync(Staff);
        await page.GotoAsync("ticket/new");
        await Assertions.Expect(page.Locator(S.NewTicketHtmlEditor)).ToBeVisibleAsync();

        await page.Locator(S.NewTicketSubmit).ClickAsync();

        await Assertions.Expect(page.Locator(S.FieldValidationErrors)).ToHaveTextAsync(
            ["The Project field is required.", "The Title field is required.", "The Type field is required.", "The Category field is required.", "This field is required."]);

        await page.Locator(S.NewTicketTitle).FillAsync(new string('x', 501));
        await page.Locator(S.NewTicketEstimatedDuration).FillAsync("abc");
        await page.Locator(S.NewTicketActualDuration).FillAsync("x1");
        await page.Locator(S.NewTicketSubmit).ClickAsync();

        await Assertions.Expect(page.Locator(S.FieldValidationErrors)).ToHaveTextAsync(
            ["The Project field is required.", "The field Title must be a string with a maximum length of 500.", "The Type field is required.", "The Category field is required.", "The field Estimated Duration must be a number.", "The field Actual Duration must be a number.", "This field is required."]);
        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "ticket/new").ToString());
        (await TicketCountAsync()).ShouldBe(37);
    }

    /// <summary>
    /// A help desk user creates a ticket for another user, assigned: the ticket's page opens with what was entered, the details as HTML,
    /// the tags, the event "created the ticket on behalf of" the owner, and the owner and the assigned user as its subscribers; the creator,
    /// the status Active and the dates are the save's (<c>TdDomainContext.PrePopulateNewTicket</c>).
    /// </summary>
    [Fact]
    [Trait("Item", "P-011")]
    public async Task A_help_desk_user_creates_a_ticket_on_behalf_of_another_user()
    {
        var page = await SignedInPageAsync(Staff);
        await page.GotoAsync("ticket/new");
        await Assertions.Expect(page.Locator(S.NewTicketHtmlEditor)).ToBeVisibleAsync();

        await fixture.ChooseAsync(page, S.NewTicketProject, "Default");
        await page.Locator(S.NewTicketTitle).FillAsync($"{TitlePrefix}Printer on fire");
        await fixture.ChooseAsync(page, S.NewTicketType, "Problem");
        await fixture.ChooseAsync(page, S.NewTicketCategory, "Hardware");
        await fixture.ChooseAsync(page, S.NewTicketPriority, "High");
        await page.Locator(S.NewTicketAffectsCustomer).CheckAsync();
        await page.Locator(S.NewTicketEstimatedDuration).FillAsync("2");
        await page.Locator(S.NewTicketTagInput).PressSequentiallyAsync("printer,fire,");
        await page.Locator(S.NewTicketHtmlEditor).ClickAsync();
        await page.Locator(S.NewTicketHtmlEditor).PressSequentiallyAsync("It smokes");
        await fixture.ChooseAsync(page, S.NewTicketOwner, "Regular User");
        await fixture.ChooseAsync(page, S.NewTicketAssignedTo, "Admin User");
        await page.Locator(S.NewTicketSubmit).ClickAsync();

        var id = await WaitForTicketIdAsync($"{TitlePrefix}Printer on fire");
        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, $"ticket/{id}").ToString());
        await Assertions.Expect(page.Locator(S.TicketHeader)).ToHaveTextAsync(["Active", $"#{id}", $"{TitlePrefix}Printer on fire"]);
        await Assertions.Expect(page.Locator(S.TicketProject)).ToHaveTextAsync("Default");
        await Assertions.Expect(page.Locator(S.TicketTags)).ToHaveTextAsync(["printer", "fire"]);
        await Assertions.Expect(page.Locator(S.TicketSummary)).ToHaveTextAsync(["High Priority Hardware Problem", "Assigned To: Admin User", "Owned By: Regular User"]);
        await Assertions.Expect(page.Locator(S.TicketDetailsText)).ToHaveTextAsync(new Regex(@"^\s*It smokes\s*$"));
        await Assertions.Expect(page.Locator(S.TicketSidebarValues).Nth(8)).ToHaveTextAsync(new Regex(@"^\s*HelpDesk User\s*$"));
        await Assertions.Expect(page.Locator(S.TicketSidebarValues).Nth(10)).ToHaveTextAsync(new Regex(@"^\s*2\.00\s*$"));
        await Assertions.Expect(page.Locator(S.TicketSidebarValues).Last).ToHaveTextAsync(new Regex(@"^\s*Regular User\s*Admin User\s*$"));
        await Assertions.Expect(page.Locator(S.TicketEventTitles)).ToHaveTextAsync(["HelpDesk User created the ticket on behalf of Regular User"]);

        (await RowAsync(id)).ShouldBe($"{StaffUserId}|{RegularUserId}|{AdminUserId}|0|High|1|2.00|printer,fire|1|It smokes");
    }

    /// <summary>
    /// A tag typed and ended by a comma, one taken from the suggestions with the arrow down and Enter, one ended by a space, and the first
    /// removed by its button: the ticket is saved with the others in their order (<c>ticket-tags.js</c>; the keys are DEV-60's on the port).
    /// </summary>
    [Fact]
    [Trait("Item", "P-011")]
    [Trait("AC", "AC-17")]
    [Trait("Deviation", "DEV-60")]
    public async Task The_tags_typed_suggested_and_removed_are_saved_in_their_order()
    {
        var page = await SignedInPageAsync(Regular);
        await page.GotoAsync("ticket/new");
        await Assertions.Expect(page.Locator(S.NewTicketHtmlEditor)).ToBeVisibleAsync();
        await fixture.ChooseAsync(page, S.NewTicketProject, "Default");
        await page.Locator(S.NewTicketTitle).FillAsync($"{TitlePrefix}Tags in order");
        await fixture.ChooseAsync(page, S.NewTicketType, "Problem");
        await fixture.ChooseAsync(page, S.NewTicketCategory, "Hardware");
        await page.Locator(S.NewTicketHtmlEditor).ClickAsync();
        await page.Locator(S.NewTicketHtmlEditor).PressSequentiallyAsync("It smokes");

        await page.Locator(S.NewTicketTagInput).PressSequentiallyAsync("printer,mo");
        await Assertions.Expect(page.Locator(S.NewTicketTagSuggestions).Filter(new() { HasText = "moretest" })).ToBeVisibleAsync();
        await page.Locator(S.NewTicketTagInput).PressAsync("ArrowDown");
        await page.Locator(S.NewTicketTagInput).PressAsync("Enter");
        await page.Locator(S.NewTicketTagInput).PressSequentiallyAsync("fire ");
        await Assertions.Expect(page.Locator(S.NewTicketTags)).ToHaveTextAsync([new Regex(@"^\s*printer\s*$"), new Regex(@"^\s*moretest\s*$"), new Regex(@"^\s*fire\s*$")]);
        await page.Locator(S.NewTicketTags).First.Locator(S.NewTicketTagRemove).ClickAsync();
        await Assertions.Expect(page.Locator(S.NewTicketTags)).ToHaveCountAsync(2);
        await page.Locator(S.NewTicketSubmit).ClickAsync();

        var id = await WaitForTicketIdAsync($"{TitlePrefix}Tags in order");
        (await RowAsync(id)).ShouldBe($"{RegularUserId}|{RegularUserId}||0||0||moretest,fire|1|It smokes");
    }

    /// <summary>
    /// An internal user creates a ticket for themself: owned by the user, nobody assigned, no priority, the event "created the ticket"
    /// and the user its one subscriber.
    /// </summary>
    [Fact]
    [Trait("Item", "P-011")]
    public async Task An_internal_user_creates_a_ticket_of_their_own()
    {
        var page = await SignedInPageAsync(Regular);
        await page.GotoAsync("ticket/new");
        await Assertions.Expect(page.Locator(S.NewTicketHtmlEditor)).ToBeVisibleAsync();

        await fixture.ChooseAsync(page, S.NewTicketProject, "Default");
        await page.Locator(S.NewTicketTitle).FillAsync($"{TitlePrefix}Need a new mouse");
        await fixture.ChooseAsync(page, S.NewTicketType, "Request");
        await fixture.ChooseAsync(page, S.NewTicketCategory, "Hardware");
        await page.Locator(S.NewTicketHtmlEditor).ClickAsync();
        await page.Locator(S.NewTicketHtmlEditor).PressSequentiallyAsync("The wheel is stuck");
        await page.Locator(S.NewTicketSubmit).ClickAsync();

        var id = await WaitForTicketIdAsync($"{TitlePrefix}Need a new mouse");
        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, $"ticket/{id}").ToString());
        await Assertions.Expect(page.Locator(S.TicketEventTitles)).ToHaveTextAsync(["Regular User created the ticket"]);
        await Assertions.Expect(page.Locator(S.TicketSidebarValues).Last).ToHaveTextAsync(new Regex(@"^\s*Regular User\s*$"));

        (await RowAsync(id)).ShouldBe($"{RegularUserId}|{RegularUserId}||0||0|||1|The wheel is stuck");
    }

    /// <summary>
    /// With the Markdown editor as the default (<c>ClientSettingExtensions.GetDefaultTextEditorType</c>), the details are typed as
    /// Markdown, kept as typed, and shown rendered.
    /// </summary>
    [Fact]
    [Trait("Item", "P-011")]
    public async Task With_the_markdown_editor_the_details_are_kept_as_markdown()
    {
        await ExecuteAsync("""UPDATE dbo.ApplicationSettings SET ClientSettingsJson = N'{"Settings":{"DefaultTextEditorType":"markdown"}}';""");
        try
        {
            var page = await SignedInPageAsync(Staff);
            await page.GotoAsync("ticket/new");
            await Assertions.Expect(page.Locator(S.NewTicketMarkdownEditor)).ToBeVisibleAsync();
            await Assertions.Expect(page.Locator(S.NewTicketHtmlEditor)).ToHaveCountAsync(0);

            await fixture.ChooseAsync(page, S.NewTicketProject, "Default");
            await page.Locator(S.NewTicketTitle).FillAsync($"{TitlePrefix}Markdown details");
            await fixture.ChooseAsync(page, S.NewTicketType, "Question");
            await fixture.ChooseAsync(page, S.NewTicketCategory, "Software");
            await page.Locator(S.NewTicketMarkdownEditor).FillAsync("Some **bold** text");
            await page.Locator(S.NewTicketSubmit).ClickAsync();

            var id = await WaitForTicketIdAsync($"{TitlePrefix}Markdown details");
            await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, $"ticket/{id}").ToString());
            await Assertions.Expect(page.Locator($"{S.TicketDetailsText} strong")).ToHaveTextAsync("bold");
            (await RowAsync(id)).ShouldEndWith("|0|Some **bold** text");
        }
        finally
        {
            await ExecuteAsync("""UPDATE dbo.ApplicationSettings SET ClientSettingsJson = N'{"Settings":{}}';""");
        }
    }

    /// <summary>
    /// Create pressed while the Markdown editor's scripts are still on their way: the ticket is saved with the details as typed. The form
    /// and its text area stand before the scripts do, so a fast user, or a slow network, gets here.
    /// </summary>
    [Fact]
    [Trait("Item", "P-011")]
    public async Task Create_pressed_before_the_markdown_editor_is_there_keeps_what_was_typed()
    {
        await ExecuteAsync("""UPDATE dbo.ApplicationSettings SET ClientSettingsJson = N'{"Settings":{"DefaultTextEditorType":"markdown"}}';""");
        try
        {
            var page = await SignedInPageAsync(Staff);
            var scripts = await HoldEditorScriptsAsync(page);
            await page.GotoAsync("ticket/new", new() { WaitUntil = WaitUntilState.Commit });
            await fixture.ChooseAsync(page, S.NewTicketProject, "Default");
            await page.Locator(S.NewTicketTitle).FillAsync($"{TitlePrefix}Early create");
            await fixture.ChooseAsync(page, S.NewTicketType, "Question");
            await fixture.ChooseAsync(page, S.NewTicketCategory, "Software");
            await page.Locator(S.NewTicketMarkdownEditor).FillAsync("Some **bold** text");

            await page.Locator(S.NewTicketSubmit).ClickAsync();
            scripts.SetResult();

            var id = await WaitForTicketIdAsync($"{TitlePrefix}Early create");
            await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, $"ticket/{id}").ToString());
            (await RowAsync(id)).ShouldEndWith("|0|Some **bold** text");
        }
        finally
        {
            await ExecuteAsync("""UPDATE dbo.ApplicationSettings SET ClientSettingsJson = N'{"Settings":{}}';""");
        }
    }

    /// <summary>
    /// While the HTML editor's scripts are still on their way, the port shows no box for the details (DEV-64); the original shows its bare
    /// text area, whose text the editor then reads as HTML, so a line break and what stands between angle brackets are lost.
    /// </summary>
    [Fact]
    [Trait("Item", "P-011")]
    [Trait("Deviation", "DEV-64")]
    public async Task The_html_details_take_no_text_before_their_editor_is_there()
    {
        var page = await SignedInPageAsync(Staff);
        var scripts = await HoldEditorScriptsAsync(page);

        await page.GotoAsync("ticket/new", new() { WaitUntil = WaitUntilState.Commit });
        await Assertions.Expect(page.Locator(S.NewTicketSubmit)).ToBeVisibleAsync();
        var bareTextArea = await page.Locator("#wmd-input-ticketDetails").IsVisibleAsync();
        scripts.SetResult();

        bareTextArea.ShouldBe(fixture.Application == ParityApplication.Original);
        await Assertions.Expect(page.Locator(S.NewTicketHtmlEditor)).ToBeVisibleAsync();
    }

    /// <summary>
    /// Holds the scripts of both editors back until the result is set: the port's module, the original's bundles or, unbundled, their files.
    /// </summary>
    private static async Task<TaskCompletionSource> HoldEditorScriptsAsync(IPage page)
    {
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await page.RouteAsync(new Regex("/js/ticket-editor|/bundles/(markdown|summernote)|/Scripts/(pagedown|summernote)/", RegexOptions.IgnoreCase), async route =>
        {
            await release.Task;
            await route.ContinueAsync();
        });
        return release;
    }

    /// <summary>
    /// The Due Date's calendar (<c>New.cshtml:59-61</c>: bootstrap-datepicker with <c>autoclose</c>, <c>clearBtn</c> and
    /// <c>todayBtn: "linked"</c>): it opens on a click, a day picked is written into the field and closes it, Clear empties the
    /// field, Today writes today's date. The browser is in US English, so the date reads month/day/year on both. On the port it is MudBlazor's
    /// calendar, which the button in the field opens (DEV-60).
    /// </summary>
    [Fact]
    [Trait("Item", "P-011")]
    [Trait("Deviation", "DEV-60")]
    public async Task The_due_dates_calendar_picks_a_day_today_and_clears()
    {
        var page = await SignedInPageAsync(Staff);
        await page.GotoAsync("ticket/new");
        await Assertions.Expect(page.Locator(S.NewTicketHtmlEditor)).ToBeVisibleAsync();
        var dueDate = page.Locator(S.NewTicketDueDate);

        var calendar = await fixture.OpenNewTicketCalendarAsync(page, S.NewTicketDueDate);
        await fixture.Day(calendar, 15).ClickAsync();
        await Assertions.Expect(dueDate).ToHaveValueAsync(new Regex(@"^\d{2}/15/\d{4}$"));
        await Assertions.Expect(calendar).ToBeHiddenAsync();

        await fixture.Clear(await fixture.OpenNewTicketCalendarAsync(page, S.NewTicketDueDate)).ClickAsync();
        await Assertions.Expect(dueDate).ToHaveValueAsync(string.Empty);

        await fixture.Today(await fixture.OpenNewTicketCalendarAsync(page, S.NewTicketDueDate)).ClickAsync();
        await Assertions.Expect(dueDate).ToHaveValueAsync(DateTime.Today.ToString("MM/dd/yyyy", System.Globalization.CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// The days picked in the calendars of the three dates, 3 April (a day that is also a month) and 25 April (one that is none), in each
    /// language. The port writes them in the order the language reads and saves the days picked (DEV-53); the original always writes
    /// month/day/year, which its form's binding reads in the server's own culture whatever the visitor's language
    /// (<c>TicketDesk.Domain/Model/Ticket.cs:101-200</c>, bound before <c>LocalizationFilter</c> runs), here this machine's: on a server that
    /// reads the day first, 3 April is saved as 4 March and 25 April is lost.
    /// </summary>
    [Theory]
    [Trait("Item", "P-011")]
    [Trait("Deviation", "DEV-53")]
    [InlineData("en-US", "04/03/{0}", "04/25/{0}")]
    [InlineData("de-DE", "03.04.{0}", "25.04.{0}")]
    [InlineData("pt-BR", "03/04/{0}", "25/04/{0}")]
    public async Task The_days_picked_in_the_calendars_are_the_ones_saved_in_every_language(string culture, string third, string twentyFifth)
    {
        var savedByTheOriginal = $"{ReadByThisMachine("04/03/{0}")}|{ReadByThisMachine("04/25/{0}")}|{ReadByThisMachine("04/03/{0}")}";
        var onPort = fixture.Application == ParityApplication.Port;
        var title = $"{TitlePrefix}Dates {culture}";
        var page = await SignedInPageAsync(Staff);
        await CalendarParity.SetLanguageAsync(page, fixture.BaseUrl, culture);
        await page.GotoAsync("ticket/new");
        await Assertions.Expect(page.Locator(S.NewTicketHtmlEditor)).ToBeVisibleAsync();

        await fixture.PickNewTicketAprilDayAsync(page, S.NewTicketDueDate, 3);
        await fixture.PickNewTicketAprilDayAsync(page, S.NewTicketTargetDate, 25);
        await fixture.PickNewTicketAprilDayAsync(page, S.NewTicketResolutionDate, 3);
        var written = $"{await page.Locator(S.NewTicketDueDate).InputValueAsync()}|{await page.Locator(S.NewTicketTargetDate).InputValueAsync()}";
        await fixture.ChooseAsync(page, S.NewTicketProject, "Default");
        await page.Locator(S.NewTicketTitle).FillAsync(title);
        await fixture.ChooseAsync(page, S.NewTicketType, "Request");
        await fixture.ChooseAsync(page, S.NewTicketCategory, "Hardware");
        await page.Locator(S.NewTicketHtmlEditor).ClickAsync();
        await page.Locator(S.NewTicketHtmlEditor).PressSequentiallyAsync("With dates");
        await page.Locator(S.NewTicketSubmit).ClickAsync();
        await WaitForTicketIdAsync(title);

        var saved = (string)(await ScalarAsync(
            "SELECT CONCAT(CONVERT(nvarchar(10), DueDate, 23), '|', CONVERT(nvarchar(10), TargetDate, 23), '|', CONVERT(nvarchar(10), ResolutionDate, 23)) FROM dbo.Tickets WHERE Title = @value;",
            title))!;
        saved.ShouldBe(OfTheYear(onPort ? "{0}-04-03|{0}-04-25|{0}-04-03" : savedByTheOriginal));
        written.ShouldBe(OfTheYear(onPort ? $"{third}|{twentyFifth}" : "04/03/{0}|04/25/{0}"));
    }

    /// <summary>The date the original's binding makes of the text: read in the server's own culture, none when it is no date there.</summary>
    private static string ReadByThisMachine(string pattern) =>
        DateTime.TryParse(OfTheYear(pattern), System.Globalization.CultureInfo.CurrentCulture, out var date)
            ? date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)
            : string.Empty;

    private static string OfTheYear(string pattern) => pattern.Replace("{0}", $"{CalendarParity.Year}", StringComparison.Ordinal);

    /// <summary>
    /// Text that is no date, typed as the due date: the port refuses it at its field and saves nothing (DEV-61); the original drops it without
    /// a message and saves the ticket without a due date.
    /// </summary>
    [Fact]
    [Trait("Item", "P-011")]
    [Trait("Deviation", "DEV-61")]
    public async Task Text_that_is_no_date_is_refused_at_its_field()
    {
        const string title = $"{TitlePrefix}No date";
        var page = await SignedInPageAsync(Staff);
        await page.GotoAsync("ticket/new");
        await Assertions.Expect(page.Locator(S.NewTicketHtmlEditor)).ToBeVisibleAsync();
        await fixture.ChooseAsync(page, S.NewTicketProject, "Default");
        await page.Locator(S.NewTicketTitle).FillAsync(title);
        await fixture.ChooseAsync(page, S.NewTicketType, "Request");
        await fixture.ChooseAsync(page, S.NewTicketCategory, "Hardware");
        await page.Locator(S.NewTicketHtmlEditor).ClickAsync();
        await page.Locator(S.NewTicketHtmlEditor).PressSequentiallyAsync("Without a date");

        await page.Locator(S.NewTicketDueDate).FillAsync("tomorrow");
        await page.Locator(S.NewTicketDueDate).PressAsync("Tab");
        await page.Locator(S.NewTicketSubmit).ClickAsync();

        string? outcome = null;
        await Eventually.UntilAsync(
            async () => (outcome = await ScalarAsync("SELECT CONCAT('saved ', CONVERT(nvarchar(10), DueDate, 23)) FROM dbo.Tickets WHERE Title = @value;", title) as string
                ?? (await page.Locator(S.FieldValidationErrors).AllInnerTextsAsync()).SingleOrDefault()) is not null,
            TimeSpan.FromSeconds(30),
            TimeSpan.FromMilliseconds(500));
        outcome.ShouldBe(fixture.Application == ParityApplication.Port ? "Due Date is not a valid date." : "saved ");
    }

    /// <summary>
    /// A duration typed on a new ticket, in each language: the port reads it in the visitor's language and refuses a thousands separator
    /// (DEV-54); the original reads it in its server's own culture.
    /// </summary>
    [Theory]
    [Trait("Item", "P-011")]
    [Trait("Deviation", "DEV-54")]
    [InlineData("en-US", "2.5", "2.50")]
    [InlineData("en-US", "2,5", DurationParity.Refused)]
    [InlineData("en-US", "1.250", "1.25")]
    [InlineData("en-US", "1,250", DurationParity.Refused)]
    [InlineData("de-DE", "2.5", DurationParity.Refused)]
    [InlineData("de-DE", "2,5", "2.50")]
    [InlineData("de-DE", "1.250", DurationParity.Refused)]
    [InlineData("de-DE", "1,250", "1.25")]
    [InlineData("pt-BR", "2.5", DurationParity.Refused)]
    [InlineData("pt-BR", "2,5", "2.50")]
    [InlineData("pt-BR", "1.250", DurationParity.Refused)]
    [InlineData("pt-BR", "1,250", "1.25")]
    public async Task A_duration_is_read_in_the_visitor_s_language(string culture, string typed, string onThePort)
    {
        var title = $"{TitlePrefix}Duration {culture} {typed}";
        var page = await SignedInPageAsync(Staff);
        await CalendarParity.SetLanguageAsync(page, fixture.BaseUrl, culture);
        await page.GotoAsync("ticket/new");
        await Assertions.Expect(page.Locator(S.NewTicketHtmlEditor)).ToBeVisibleAsync();
        await fixture.ChooseAsync(page, S.NewTicketProject, "Default");
        await page.Locator(S.NewTicketTitle).FillAsync(title);
        await fixture.ChooseAsync(page, S.NewTicketType, "Request");
        await fixture.ChooseAsync(page, S.NewTicketCategory, "Hardware");
        await page.Locator(S.NewTicketHtmlEditor).ClickAsync();
        await page.Locator(S.NewTicketHtmlEditor).PressSequentiallyAsync("With a duration");

        await page.Locator(S.NewTicketEstimatedDuration).FillAsync(typed);
        await page.Locator(S.NewTicketSubmit).ClickAsync();

        (await DurationOutcomeAsync(page, title)).ShouldBe(fixture.Application == ParityApplication.Port ? onThePort : DurationParity.OnTheOriginal(typed));
    }

    /// <summary>The duration saved with the ticket of this title, or refused once the page shows a field's message.</summary>
    private async Task<string> DurationOutcomeAsync(IPage page, string title)
    {
        string? outcome = null;
        await Eventually.UntilAsync(
            async () => (outcome = await ScalarAsync("SELECT CONVERT(nvarchar(20), EstimatedDuration) FROM dbo.Tickets WHERE Title = @value;", title) as string
                ?? (await page.Locator(S.FieldValidationErrors).CountAsync() == 1 ? DurationParity.Refused : null)) is not null,
            TimeSpan.FromSeconds(30),
            TimeSpan.FromMilliseconds(500));
        return outcome ?? "neither saved nor refused";
    }

    /// <summary>
    /// Leaving the New Ticket page by Back to List, with its editors started, raises no script error and shows no error: the ticket
    /// center opens as on any other navigation.
    /// </summary>
    [Fact]
    [Trait("Item", "P-011")]
    public async Task Leaving_the_form_shows_no_error()
    {
        var page = await SignedInPageAsync(Staff);
        var errors = new List<string>();
        page.PageError += (_, error) => errors.Add(error);
        await page.GotoAsync("ticket/new");
        await Assertions.Expect(page.Locator(S.NewTicketHtmlEditor)).ToBeVisibleAsync();

        await page.Locator(S.NewTicketBackLink).ClickAsync();

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "tickets").ToString());
        await Assertions.Expect(page.Locator("#blazor-error-ui")).ToBeHiddenAsync();
        errors.ShouldBeEmpty();
    }

    /// <summary>
    /// With the Markdown editor, Preview shows the details rendered and Edit the text again, on the same page
    /// (<c>New.cshtml:189-204</c>, Bootstrap's tabs).
    /// </summary>
    [Fact]
    [Trait("Item", "P-011")]
    public async Task The_markdown_editors_preview_and_edit_tabs_stay_on_the_page()
    {
        await ExecuteAsync("""UPDATE dbo.ApplicationSettings SET ClientSettingsJson = N'{"Settings":{"DefaultTextEditorType":"markdown"}}';""");
        try
        {
            var page = await SignedInPageAsync(Staff);
            await page.GotoAsync("ticket/new");
            await Assertions.Expect(page.Locator(S.NewTicketMarkdownEditor)).ToBeVisibleAsync();

            // the editor's script may start after the text area shows: PageDown's run writes its button row, on both
            await Assertions.Expect(page.Locator("#wmd-button-row-ticketDetails")).ToHaveCountAsync(1);
            await page.Locator(S.NewTicketMarkdownEditor).FillAsync("Some **bold** text");

            await page.Locator(S.MarkdownPreviewTab).ClickAsync();

            await Assertions.Expect(page.Locator("#wmd-preview-ticketDetails strong")).ToHaveTextAsync("bold");
            await Assertions.Expect(page.Locator("#wmd-preview-ticketDetails")).ToBeVisibleAsync();
            await Assertions.Expect(page.Locator(S.NewTicketMarkdownEditor)).ToBeHiddenAsync();
            await Assertions.Expect(page).ToHaveURLAsync(new Regex(@"/ticket/new(#tab2)?$"));

            await page.Locator(S.MarkdownEditTab).ClickAsync();

            await Assertions.Expect(page.Locator(S.NewTicketMarkdownEditor)).ToBeVisibleAsync();
            await Assertions.Expect(page.Locator(S.NewTicketMarkdownEditor)).ToHaveValueAsync("Some **bold** text");
            await Assertions.Expect(page).ToHaveURLAsync(new Regex(@"/ticket/new(#tab[12])?$"));
        }
        finally
        {
            await ExecuteAsync("""UPDATE dbo.ApplicationSettings SET ClientSettingsJson = N'{"Settings":{}}';""");
        }
    }

    /// <summary>
    /// What the formatted editor stores for the same typing: two paragraphs, a bold word by its key, a list by its key. The port's summernote is a
    /// later version than the original's (DEV-31): it leaves the first line without its paragraph and writes bold as an element.
    /// </summary>
    [Fact]
    [Trait("Item", "P-011")]
    [Trait("Deviation", "DEV-31")]
    [Trait("AC", "AC-19")]
    public async Task The_formatted_details_are_stored_as_they_are_typed()
    {
        const string title = $"{TitlePrefix}Formatted details";
        var page = await SignedInPageAsync(Staff);
        await page.GotoAsync("ticket/new");
        var editor = page.Locator(S.NewTicketHtmlEditor);
        await Assertions.Expect(editor).ToBeVisibleAsync();
        await FillRequiredAsync(page, title);

        await editor.ClickAsync();
        await editor.PressSequentiallyAsync("It smokes");
        await editor.PressAsync("Enter");
        await editor.PressAsync("Control+b");
        await editor.PressSequentiallyAsync("badly");
        await editor.PressAsync("Control+b");
        await editor.PressSequentiallyAsync(" <today>");
        await editor.PressAsync("Enter");
        await editor.PressAsync("Control+Shift+Digit7");
        await editor.PressSequentiallyAsync("first");
        await editor.PressAsync("Enter");
        await editor.PressSequentiallyAsync("second");
        await page.Locator(S.NewTicketSubmit).ClickAsync();

        (await RowAsync(await WaitForTicketIdAsync(title))).ShouldEndWith(
            fixture.Application == ParityApplication.Port
                ? "|1|It smokes<p><b>badly</b>&nbsp;&lt;today&gt;</p><ul><li>first</li><li>second</li></ul>"
                : """|1|<p>It smokes</p><p><span style="font-weight: bold;">badly</span>&nbsp;&lt;today&gt;</p><ul><li>first</li><li>second</li></ul>""");
    }

    /// <summary>
    /// What the Markdown editor stores for the same typing and the same buttons. The original's form post writes a line's end as two characters,
    /// the port's JSON request as the browser holds it, one (DEV-27).
    /// </summary>
    [Fact]
    [Trait("Item", "P-011")]
    [Trait("Deviation", "DEV-27")]
    [Trait("AC", "AC-19")]
    public async Task The_markdown_details_are_stored_as_they_are_typed()
    {
        const string title = $"{TitlePrefix}Markdown buttons";
        await ExecuteAsync("""UPDATE dbo.ApplicationSettings SET ClientSettingsJson = N'{"Settings":{"DefaultTextEditorType":"markdown"}}';""");
        try
        {
            var page = await SignedInPageAsync(Staff);
            await page.GotoAsync("ticket/new");
            var editor = page.Locator(S.NewTicketMarkdownEditor);
            await Assertions.Expect(page.Locator("#wmd-button-row-ticketDetails")).ToHaveCountAsync(1);
            await FillRequiredAsync(page, title);

            await editor.PressSequentiallyAsync("It smokes ");
            await page.Locator("#wmd-bold-button-ticketDetails").ClickAsync();
            await editor.PressSequentiallyAsync("badly");
            await editor.PressAsync("End");
            await editor.PressAsync("Enter");
            await page.Locator("#wmd-ulist-button-ticketDetails").ClickAsync();
            await editor.PressSequentiallyAsync("first");
            await page.Locator(S.NewTicketSubmit).ClickAsync();

            (await RowAsync(await WaitForTicketIdAsync(title))).ShouldEndWith(
                fixture.Application == ParityApplication.Port ? "|0|It smokes **badly**\n\n - first" : "|0|It smokes **badly**\r\n\r\n - first");
        }
        finally
        {
            await ExecuteAsync("""UPDATE dbo.ApplicationSettings SET ClientSettingsJson = N'{"Settings":{}}';""");
        }
    }

    /// <summary>The required fields but the details.</summary>
    private async Task FillRequiredAsync(IPage page, string title)
    {
        await fixture.ChooseAsync(page, S.NewTicketProject, "Default");
        await page.Locator(S.NewTicketTitle).FillAsync(title);
        await fixture.ChooseAsync(page, S.NewTicketType, "Request");
        await fixture.ChooseAsync(page, S.NewTicketCategory, "Hardware");
    }

    /// <summary>
    /// The created ticket's row: creator, owner, assigned user, status, priority, affects customer, estimated duration, tags, whether the
    /// details are HTML, and the details, read with the same SQL on both.
    /// </summary>
    private async Task<string> RowAsync(int id) =>
        (string)(await ScalarAsync(
            """
            SELECT CONCAT_WS(N'|', CreatedBy, Owner, ISNULL(AssignedTo, N''), TicketStatus, ISNULL(Priority, N''), CONVERT(int, AffectsCustomer),
                ISNULL(CONVERT(nvarchar(20), EstimatedDuration), N''), ISNULL(TagList, N''), CONVERT(int, IsHtml), Details)
            FROM dbo.Tickets WHERE TicketId = CONVERT(int, @value);
            """,
            id.ToString(System.Globalization.CultureInfo.InvariantCulture)))!;

    /// <summary>The id of the ticket with this title, once the save has written it.</summary>
    private async Task<int> WaitForTicketIdAsync(string title)
    {
        int? id = null;
        var saved = await Eventually.UntilAsync(
            async () => (id = await ScalarAsync("SELECT TicketId FROM dbo.Tickets WHERE Title = @value;", title) as int?) is not null,
            TimeSpan.FromSeconds(30),
            TimeSpan.FromMilliseconds(500));
        return saved && id is { } found ? found : throw new TimeoutException($"No ticket {title} was saved.");
    }

    /// <summary>The number of the project with this name, as the original's list holds it.</summary>
    private async Task<string> ProjectIdAsync(string name) => (string)(await ScalarAsync("SELECT CONVERT(nvarchar(10), ProjectId) FROM dbo.Projects WHERE ProjectName = @value;", name))!; // the demo data has it

    private async Task<int> TicketCountAsync() => (int)(await ScalarAsync("SELECT COUNT(*) FROM dbo.Tickets WHERE @value = @value;", "x"))!;

    /// <summary>The tickets and the settings the tests added, the same SQL on both.</summary>
    private Task CleanUpAsync() => ExecuteAsync(
        $"""
        DELETE n FROM dbo.TicketEventNotifications n JOIN dbo.Tickets t ON t.TicketId = n.TicketId WHERE t.Title LIKE N'{TitlePrefix}%';
        DELETE s FROM dbo.TicketSubscribers s JOIN dbo.Tickets t ON t.TicketId = s.TicketId WHERE t.Title LIKE N'{TitlePrefix}%';
        DELETE e FROM dbo.TicketEvents e JOIN dbo.Tickets t ON t.TicketId = e.TicketId WHERE t.Title LIKE N'{TitlePrefix}%';
        DELETE g FROM dbo.TicketTags g JOIN dbo.Tickets t ON t.TicketId = g.TicketId WHERE t.Title LIKE N'{TitlePrefix}%';
        DELETE FROM dbo.Tickets WHERE Title LIKE N'{TitlePrefix}%';
        DELETE FROM dbo.UserSettings WHERE UserId IN (N'{RegularUserId}', N'{StaffUserId}', N'{AdminUserId}');
        UPDATE dbo.ApplicationSettings SET ClientSettingsJson = N'{"{"}"Settings":{"{}"}{"}"}';
        """);

    /// <summary>A page signed in as <paramref name="userName"/> (password 123456), waited for until the account menu shows.</summary>
    private async Task<IPage> SignedInPageAsync(string userName)
    {
        var page = await fixture.NewPageAsync();
        await page.GotoAsync("user/sign-in");
        await page.Locator(S.SignInUserNameOrEmail).FillAsync(userName);
        await page.Locator(S.SignInPassword).FillAsync(DemoPassword);
        await page.Locator(S.SignInSubmit).ClickAsync();
        await Assertions.Expect(page).ToHaveURLAsync(fixture.BaseUrl.ToString());
        await Assertions.Expect(page.Locator(S.UserMenuToggle)).ToBeVisibleAsync();
        return page;
    }

    private async Task<object?> ScalarAsync(string sql, string value, string? role = null)
    {
        await using var connection = new SqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddWithValue("@value", value);
        if (role is not null)
        {
            command.Parameters.AddWithValue("@role", role);
        }

        return await command.ExecuteScalarAsync();
    }

    private async Task ExecuteAsync(string sql)
    {
        await using var connection = new SqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }
}
