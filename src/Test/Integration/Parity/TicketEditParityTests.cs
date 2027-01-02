using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.Playwright;
using Shouldly;

namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// Roadmap item P-013: Edit, the activity that changes a ticket's information. Original: <c>TicketDesk.Web.Client/Controllers/TicketActivityController.cs</c>
/// (<c>LoadActivity</c> with the project list, <c>EditTicketInfo</c>, <c>PerformTicketAction</c>), <c>Views/TicketActivity/_EditTicketInfo.cshtml</c>,
/// <c>Models/Extensions/TicketExtensions.cs</c> (the lists and what the role and the permissions allow), <c>TicketDesk.Domain/TicketActionManager.cs:113-230</c>
/// (each change set and listed in the event) and <c>TdDomainContext.PrePopulateModifiedTicket</c> (the tags' rows, the subscribers). The form
/// is part of the ticket's page and its post a JSON request to the API (DEV-27). The durations stay whole numbers but in the
/// tests of DEV-54: the original reads them in the server's culture. Each test puts the tickets, their tags, events and subscribers back as it found them, with the same SQL on both.
/// </summary>
[Collection(ParityGroup.Name)]
public sealed class TicketEditParityTests(ParityFixture fixture) : IAsyncLifetime
{
    private const string DemoPassword = "123456";
    private const string Staff = "staff@example.com";
    private const string Regular = "user@example.com";
    private const string Admin = "admin@example.com";

    private ParitySelectors S => fixture.Selectors;

    public Task InitializeAsync() => ExecuteAsync(
        """
        IF OBJECT_ID(N'dbo.p013_Tickets', N'U') IS NOT NULL DROP TABLE dbo.p013_Tickets;
        IF OBJECT_ID(N'dbo.p013_Tags', N'U') IS NOT NULL DROP TABLE dbo.p013_Tags;
        SELECT TicketId, ProjectId, Title, TicketType, Category, Priority, TagList, Owner, AssignedTo, Details, EstimatedDuration, ActualDuration,
            DueDate, TargetDate, ResolutionDate, LastUpdateBy, LastUpdateDate
        INTO dbo.p013_Tickets FROM dbo.Tickets;
        SELECT TicketTagId, TicketId, TagName INTO dbo.p013_Tags FROM dbo.TicketTags;
        DELETE FROM dbo.TicketSubscribers;
        """);

    public async Task DisposeAsync()
    {
        await fixture.ClosePagesAsync();
        await ExecuteAsync(
            """
            DELETE FROM dbo.TicketEventNotifications;
            DELETE FROM dbo.TicketEvents WHERE ForActivity NOT IN (32768, 65536);
            DELETE FROM dbo.TicketSubscribers;
            UPDATE t SET t.ProjectId = s.ProjectId, t.Title = s.Title, t.TicketType = s.TicketType, t.Category = s.Category, t.Priority = s.Priority,
                t.TagList = s.TagList, t.Owner = s.Owner, t.AssignedTo = s.AssignedTo, t.Details = s.Details, t.EstimatedDuration = s.EstimatedDuration,
                t.ActualDuration = s.ActualDuration, t.DueDate = s.DueDate, t.TargetDate = s.TargetDate, t.ResolutionDate = s.ResolutionDate,
                t.LastUpdateBy = s.LastUpdateBy, t.LastUpdateDate = s.LastUpdateDate
            FROM dbo.Tickets t JOIN dbo.p013_Tickets s ON s.TicketId = t.TicketId;
            DELETE FROM dbo.TicketTags;
            SET IDENTITY_INSERT dbo.TicketTags ON;
            INSERT INTO dbo.TicketTags (TicketTagId, TicketId, TagName) SELECT TicketTagId, TicketId, TagName FROM dbo.p013_Tags;
            SET IDENTITY_INSERT dbo.TicketTags OFF;
            DROP TABLE dbo.p013_Tickets;
            DROP TABLE dbo.p013_Tags;
            """);
    }

    /// <summary>
    /// A help desk user's Edit form shows the ticket as it is: the project list (more than one project), the title, the settings' lists with the
    /// ticket's values chosen, the tags, the details in the ticket's own editor, every ticket user as owner, the owner chosen; then the comment
    /// (<c>_EditTicketInfo.cshtml</c>, <c>TicketExtensions.cs:89-176</c>).
    /// </summary>
    [Fact]
    [Trait("Item", "P-013")]
    public async Task The_form_of_a_help_desk_user_shows_the_ticket_as_it_is()
    {
        var id = await TicketIdAsync("Test Ticket A");
        await AssignAsync(id, Staff);
        var page = await TicketPageAsync(Staff, id);

        await OpenEditAsync(page);

        await Assertions.Expect(page.Locator(S.ActivityLabels)).ToHaveTextAsync(
            ["Project", "Title", "Type", "Category", "Priority", "Tags", "Due Date", "Target Date", "Resolution Date", "Estimated Duration", "Actual Duration", "Details", "Owner", "Comment"]);
        await ExpectListAsync(page, "ProjectId", ["-- select --", "Default", "NullSoft"], await ProjectIdAsync("Default"), "Default");
        await Assertions.Expect(page.Locator("#activityPanel #Title")).ToHaveValueAsync("Test Ticket A");
        await ExpectListAsync(page, "TicketType", ["-- select --", "Problem", "Question", "Request"], "Problem", "Problem");
        await Assertions.Expect(page.Locator("#activityPanel #Category")).ToHaveValueAsync("Software");
        await ExpectListAsync(page, "Priority", ["-- select --", "High", "Medium", "Low"], "Low", "Low");
        await Assertions.Expect(page.Locator("#activityPanel #affectsCustomer")).Not.ToBeCheckedAsync();
        await Assertions.Expect(page.Locator(S.EditTagChoices)).ToHaveTextAsync([new Regex(@"^\W*test\s*$"), new Regex(@"^\W*moretest\s*$")]);
        await Assertions.Expect(page.Locator(S.EditDueDate)).ToHaveValueAsync(string.Empty);
        await Assertions.Expect(page.Locator("#activityPanel #EstimatedDuration")).ToHaveValueAsync(string.Empty);
        await Assertions.Expect(page.Locator("#activityPanel #wmd-input-ticketDetails")).ToHaveValueAsync(new Regex("^Lorem ipsum dolor sit amet"));
        await ExpectListAsync(page, "Owner", ["Admin User", "HelpDesk User", "Regular User"], await UserIdAsync(Regular), "Regular User");
        await Assertions.Expect(page.Locator(S.ActivitySubmit)).ToHaveTextAsync("Edit");
    }

    /// <summary>
    /// Every field changed is saved, and the event lists each change after the comment, in the original's order, old and new values for those
    /// it names (<c>TicketActionManager.cs:137-227</c>); the page shows the ticket again. The tags' rows follow the original's save: the tag kept
    /// gets a second row, the tag removed loses its row, the tag added gets none (<c>TdDomainContext.cs:336-350</c>); the owner, the old owner and
    /// the assignee are subscribed.
    /// </summary>
    [Fact]
    [Trait("Item", "P-013")]
    public async Task Every_change_is_saved_and_listed_in_the_event()
    {
        var id = await TicketIdAsync("Test Ticket A");
        await AssignAsync(id, Staff);
        var page = await TicketPageAsync(Staff, id);
        await OpenEditAsync(page);

        await fixture.ChooseAsync(page, "#activityPanel #ProjectId", "NullSoft");
        await page.Locator("#activityPanel #Title").FillAsync("Printer jams");
        await fixture.ChooseAsync(page, "#activityPanel #TicketType", "Request");
        await fixture.ChooseAsync(page, "#activityPanel #Category", "Network");
        await fixture.ChooseAsync(page, "#activityPanel #Priority", "High");
        await page.Locator($"{S.EditTagChoices}:has-text('moretest') {S.EditTagRemove}").ClickAsync();
        await Assertions.Expect(page.Locator(S.EditTagChoices)).ToHaveCountAsync(1);
        await page.Locator(S.EditTagInput).PressSequentiallyAsync("printer,");
        await Assertions.Expect(page.Locator(S.EditTagChoices)).ToHaveCountAsync(2);
        await page.Locator("#activityPanel #EstimatedDuration").FillAsync("3");
        await page.Locator("#activityPanel #ActualDuration").FillAsync("1");
        await page.Locator("#activityPanel #wmd-input-ticketDetails").FillAsync("The printer on the second floor jams.");
        await fixture.ChooseAsync(page, "#activityPanel #Owner", "Admin User");
        await page.Locator(S.ActivityCommentEditor).ClickAsync();
        await page.Locator(S.ActivityCommentEditor).PressSequentiallyAsync("Updated.");
        await page.Locator(S.ActivitySubmit).ClickAsync();

        await Assertions.Expect(page.Locator(S.ActivitySubmit)).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator(S.TicketEventTitles)).ToHaveTextAsync(["HelpDesk User modified ticket", "Regular User created the ticket"]);
        await Assertions.Expect(page.Locator(S.TicketEventComments)).ToHaveTextAsync([Words(
            "Updated.", "Changes:", "Title", "Project: from \"Default\" to \"NullSoft\"", "Details", "Tags", "Priority: from \"Low\" to \"High\"",
            "Type: from \"Problem\" to \"Request\"", "Category: from \"Software\" to \"Network\"", "Estimated Duration: from \"\" to \"3\"",
            "Actual Duration: from \"\" to \"1\"", "Owner: from \"Regular User\" to \"Admin User\"")]);
        await Assertions.Expect(page.Locator(S.TicketHeader).Nth(2)).ToHaveTextAsync(new Regex(@"^\s*Printer jams\s*$"));
        await Assertions.Expect(page.Locator(S.TicketProject)).ToHaveTextAsync(new Regex(@"^\s*NullSoft\s*$"));
        await Assertions.Expect(page.Locator(S.TicketTags)).ToHaveTextAsync([new Regex(@"^\s*test\s*$"), new Regex(@"^\s*printer\s*$")]);
        await Assertions.Expect(page.Locator(S.TicketSummary)).ToHaveTextAsync(["High Priority Network Request", "Assigned To: HelpDesk User", "Owned By: Admin User"]);
        await Assertions.Expect(page.Locator(S.TicketDetailsText)).ToHaveTextAsync(new Regex(@"^\s*The printer on the second floor jams\.\s*$"));

        (await ListAsync(
            "SELECT CONCAT(p.ProjectName, '|', t.Title, '|', t.TicketType, '|', t.Category, '|', t.Priority, '|', t.TagList, '|', u.UserName, '|', t.EstimatedDuration, '|', t.ActualDuration, '|', t.Details) FROM dbo.Tickets t JOIN dbo.Projects p ON p.ProjectId = t.ProjectId JOIN dbo.IdentityUsers u ON u.Id = t.Owner WHERE t.TicketId = @id;",
            id)).ShouldBe(["NullSoft|Printer jams|Request|Network|High|test,printer|admin@example.com|3.00|1.00|The printer on the second floor jams."]);
        (await ListAsync("SELECT TagName FROM dbo.TicketTags WHERE TicketId = @id ORDER BY TagName;", id)).ShouldBe(["test", "test"]);
        (await ListAsync(
            "SELECT u.UserName FROM dbo.TicketSubscribers s JOIN dbo.IdentityUsers u ON u.Id = s.SubscriberId WHERE s.TicketId = @id ORDER BY u.UserName;", id))
            .ShouldBe([Admin, Staff, Regular]);
    }

    /// <summary>Cancel writes nothing; Edit with nothing changed writes its event with an empty list of changes (<c>TicketActionManager.cs:137-142, 225-227</c>).</summary>
    [Fact]
    [Trait("Item", "P-013")]
    public async Task Cancel_writes_nothing_and_an_unchanged_edit_lists_no_change()
    {
        var id = await TicketIdAsync("Test Ticket A");
        await AssignAsync(id, Staff);
        var page = await TicketPageAsync(Staff, id);
        await OpenEditAsync(page);
        await page.Locator("#activityPanel #Title").FillAsync("Not kept");

        await page.Locator(S.ActivityCancel).ClickAsync();

        await Assertions.Expect(page.Locator(S.ActivitySubmit)).ToHaveCountAsync(0);
        (await EventsAsync(id)).ShouldBeEmpty();

        await OpenEditAsync(page);
        await page.Locator(S.ActivitySubmit).ClickAsync();

        await Assertions.Expect(page.Locator(S.ActivitySubmit)).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator(S.TicketEventTitles)).ToHaveTextAsync(["HelpDesk User modified ticket", "Regular User created the ticket"]);
        await Assertions.Expect(page.Locator(S.TicketEventComments)).ToHaveTextAsync([Words("Changes:")]);
        (await ListAsync("SELECT CONCAT(Title, '|', Priority, '|', TagList) FROM dbo.Tickets WHERE TicketId = @id;", id)).ShouldBe(["Test Ticket A|Low|test,moretest"]);
        (await ListAsync("SELECT TagName FROM dbo.TicketTags WHERE TicketId = @id ORDER BY TagName;", id)).ShouldBe(["moretest", "test"]);
    }

    /// <summary>
    /// An empty title fails the original's save (its entity validation, a server error): the form stays as typed without a message and nothing
    /// is saved. A duration that is no number shows the binding's message under its field, the form stays and nothing is saved
    /// (<c>TicketActivityController.cs:277-302</c>).
    /// </summary>
    [Theory]
    [Trait("Item", "P-013")]
    [InlineData("Title", "", new string[0])]
    [InlineData("EstimatedDuration", "abc", new[] { "The value 'abc' is invalid." })]
    public async Task A_form_the_save_refuses_stays_and_nothing_is_saved(string field, string value, string[] messages)
    {
        var id = await TicketIdAsync("Test Ticket A");
        await AssignAsync(id, Staff);
        var page = await TicketPageAsync(Staff, id);
        await OpenEditAsync(page);

        await page.Locator($"#activityPanel #{field}").FillAsync(value);
        await page.Locator(S.ActivitySubmit).ClickAsync();
        await Eventually.UntilAsync(async () => await page.Locator(S.ActivitySubmit).CountAsync() == 0, TimeSpan.FromSeconds(3)); // the form closing, if the save took it

        await Assertions.Expect(page.Locator(S.ActivitySubmit)).ToHaveCountAsync(1);
        await Assertions.Expect(page.Locator($"#activityPanel #{field}")).ToHaveValueAsync(value);
        await Assertions.Expect(page.Locator(S.EditFieldErrors)).ToHaveTextAsync(messages);
        (await EventsAsync(id)).ShouldBeEmpty();
        (await ListAsync("SELECT CONCAT(Title, '|', EstimatedDuration) FROM dbo.Tickets WHERE TicketId = @id;", id)).ShouldBe(["Test Ticket A|"]);
    }

    /// <summary>
    /// An internal user, owner of the ticket, gets the form the default permissions allow: no priority, the tags, no owner
    /// (<c>AllowEditPriorityList</c>, <c>AllowEditTags</c>, <c>AllowSetOwner</c>); a change of the title and the tags is saved and listed.
    /// </summary>
    [Fact]
    [Trait("Item", "P-013")]
    public async Task An_internal_user_edits_what_the_permissions_allow()
    {
        var id = await TicketIdAsync("Test Ticket A");
        var page = await TicketPageAsync(Regular, id);
        await OpenEditAsync(page);

        await Assertions.Expect(page.Locator(S.ActivityLabels)).ToHaveTextAsync(
            ["Project", "Title", "Type", "Category", "Tags", "Due Date", "Target Date", "Resolution Date", "Estimated Duration", "Actual Duration", "Details", "Comment"]);
        await Assertions.Expect(page.Locator("#activityPanel #Priority")).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator("#activityPanel #Owner")).ToHaveCountAsync(0);

        await page.Locator("#activityPanel #Title").FillAsync("My printer jams");
        await page.Locator(S.EditTagInput).PressSequentiallyAsync("printer,");
        await Assertions.Expect(page.Locator(S.EditTagChoices)).ToHaveCountAsync(3);
        await page.Locator(S.ActivitySubmit).ClickAsync();

        await Assertions.Expect(page.Locator(S.TicketEventTitles)).ToHaveTextAsync(["Regular User modified ticket", "Regular User created the ticket"]);
        await Assertions.Expect(page.Locator(S.TicketEventComments)).ToHaveTextAsync([Words("Changes:", "Title", "Tags")]);
        await Assertions.Expect(page.Locator(S.TicketTags)).ToHaveTextAsync([new Regex(@"^\s*test\s*$"), new Regex(@"^\s*moretest\s*$"), new Regex(@"^\s*printer\s*$")]);
        (await ListAsync("SELECT CONCAT(Title, '|', Priority, '|', TagList) FROM dbo.Tickets WHERE TicketId = @id;", id)).ShouldBe(["My printer jams|Low|test,moretest,printer"]);
    }

    /// <summary>
    /// Edit with days picked in the calendars of the three dates, 3 April and 25 April, in each language: the port saves the days picked
    /// (DEV-53); the original's calendar always writes month/day/year, which its server reads in the visitor's language.
    /// </summary>
    [Theory]
    [Trait("Item", "P-013")]
    [Trait("Deviation", "DEV-53")]
    [InlineData("en-US", "{0}-04-03|{0}-04-25|{0}-04-03")]
    [InlineData("de-DE", "{0}-03-04||{0}-03-04")]
    [InlineData("pt-BR", "{0}-03-04||{0}-03-04")]
    public async Task The_days_picked_in_the_calendars_are_the_ones_saved_in_every_language(string culture, string savedByTheOriginal)
    {
        var id = await TicketIdAsync("Test Ticket A");
        await AssignAsync(id, Staff);
        var page = await TicketPageAsync(Staff, id, culture);
        await OpenEditAsync(page);

        await fixture.PickAprilDayAsync(page, S.EditDueDate, 3);
        await fixture.PickAprilDayAsync(page, S.EditTargetDate, 25);
        await fixture.PickAprilDayAsync(page, S.EditResolutionDate, 3);
        await page.Locator(S.ActivitySubmit).ClickAsync();

        await Assertions.Expect(page.Locator(S.ActivitySubmit)).ToHaveCountAsync(0);
        (await DatesAsync(id)).ShouldBe([OfTheYear(fixture.Application == ParityApplication.Port ? "{0}-04-03|{0}-04-25|{0}-04-03" : savedByTheOriginal)]);
    }

    /// <summary>
    /// A date the ticket already has, its calendar opened and left again without a choice, stays as it is in every language on the port
    /// (DEV-53); the original's calendar writes the text again as month/day/year when it closes.
    /// </summary>
    [Theory]
    [Trait("Item", "P-013")]
    [Trait("Deviation", "DEV-53")]
    [InlineData("en-US", "{0}-04-25||")]
    [InlineData("de-DE", "{0}-04-01||")]
    [InlineData("pt-BR", "{0}-04-01||")]
    public async Task A_date_whose_calendar_is_only_opened_and_left_stays_as_it_is(string culture, string savedByTheOriginal)
    {
        var id = await TicketIdAsync("Test Ticket A");
        await AssignAsync(id, Staff);
        await ExecuteAsync($"UPDATE dbo.Tickets SET DueDate = '{CalendarParity.Year}-04-25T00:00:00+02:00' WHERE TicketId = {id};");
        var page = await TicketPageAsync(Staff, id, culture);
        await OpenEditAsync(page);

        var calendar = await fixture.OpenCalendarAsync(page, S.EditDueDate);
        await fixture.LeaveCalendarAsync(page, calendar, "#activityPanel #Title");
        await page.Locator(S.ActivitySubmit).ClickAsync();

        await Assertions.Expect(page.Locator(S.ActivitySubmit)).ToHaveCountAsync(0);
        (await DatesAsync(id)).ShouldBe([OfTheYear(fixture.Application == ParityApplication.Port ? "{0}-04-25||" : savedByTheOriginal)]);
    }

    /// <summary>
    /// A date typed that is none: the original lists it as a change and keeps the date the ticket had, without a message
    /// (<c>TicketDesk.Domain/Model/Ticket.cs</c>); the port refuses it at its field, and nothing is saved (DEV-61).
    /// </summary>
    [Fact]
    [Trait("Item", "P-013")]
    [Trait("AC", "AC-16")]
    [Trait("Deviation", "DEV-61")]
    public async Task Text_that_is_no_date_is_refused_on_the_port_alone()
    {
        var onPort = fixture.Application == ParityApplication.Port;
        var id = await TicketIdAsync("Test Ticket A");
        await AssignAsync(id, Staff);
        await ExecuteAsync($"UPDATE dbo.Tickets SET DueDate = '{CalendarParity.Year}-04-25T00:00:00+02:00' WHERE TicketId = {id};");
        var page = await TicketPageAsync(Staff, id);
        await OpenEditAsync(page);

        await page.Locator(S.EditDueDate).FillAsync("tomorrow");
        await page.Locator(S.ActivitySubmit).ClickAsync(new() { Force = true });

        await Assertions.Expect(page.Locator(S.EditFieldErrors)).ToHaveTextAsync(onPort ? ["Due Date is not a valid date."] : []);
        await Assertions.Expect(page.Locator(S.ActivitySubmit)).ToHaveCountAsync(onPort ? 1 : 0);
        (await EventsAsync(id)).Count.ShouldBe(onPort ? 0 : 1);
        (await DatesAsync(id)).ShouldBe([OfTheYear("{0}-04-25||")]);
    }

    /// <summary>
    /// A duration typed on Edit, in each language: the port reads it in the visitor's language, as its form shows it, and refuses a thousands
    /// separator (DEV-54); the original reads it in its server's own culture.
    /// </summary>
    [Theory]
    [Trait("Item", "P-013")]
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
        var id = await TicketIdAsync("Test Ticket A");
        await AssignAsync(id, Staff);
        var page = await TicketPageAsync(Staff, id, culture);
        await OpenEditAsync(page);

        await page.Locator("#activityPanel #EstimatedDuration").FillAsync(typed);
        await page.Locator(S.ActivitySubmit).ClickAsync();

        (await DurationOutcomeAsync(page, id)).ShouldBe(fixture.Application == ParityApplication.Port ? onThePort : DurationParity.OnTheOriginal(typed));
    }

    /// <summary>
    /// Edit saved as its form was filled, on a ticket with an estimated duration of 2.5, in each language: the port keeps the duration
    /// (DEV-54); the original reads what it wrote in the visitor's language in its server's own culture, and so may refuse it.
    /// </summary>
    [Theory]
    [Trait("Item", "P-013")]
    [Trait("Deviation", "DEV-54")]
    [InlineData("en-US", "2.50")]
    [InlineData("de-DE", "2,50")]
    [InlineData("pt-BR", "2,50")]
    public async Task Edit_saved_untouched_keeps_the_duration(string culture, string shown)
    {
        var id = await TicketIdAsync("Test Ticket A");
        await AssignAsync(id, Staff);
        await ExecuteAsync($"UPDATE dbo.Tickets SET EstimatedDuration = 2.5 WHERE TicketId = {id};");
        var page = await TicketPageAsync(Staff, id, culture);
        await OpenEditAsync(page);
        await Assertions.Expect(page.Locator("#activityPanel #EstimatedDuration")).ToHaveValueAsync(shown);

        await page.Locator(S.ActivitySubmit).ClickAsync();

        (await DurationOutcomeAsync(page, id)).ShouldBe(fixture.Application == ParityApplication.Port ? "2.50" : DurationParity.OnTheOriginal(shown));
    }

    /// <summary>A list of Edit: its choices in their order, and the one chosen.</summary>
    private async Task ExpectListAsync(IPage page, string list, string[] choices, string value, string text)
    {
        var field = $"#activityPanel #{list}";
        await Assertions.Expect(await fixture.OpenChoicesAsync(page, field)).ToHaveTextAsync(choices);
        await fixture.CloseChoicesAsync(page);
        await fixture.ExpectChosenAsync(page, field, value, text);
    }

    private async Task<string> ProjectIdAsync(string name) =>
        (await ListAsync($"SELECT CONVERT(nvarchar(10), ProjectId) FROM dbo.Projects WHERE ProjectName = N'{name}';", 0)).Single();

    private async Task<string> UserIdAsync(string userName) =>
        (await ListAsync($"SELECT Id FROM dbo.IdentityUsers WHERE UserName = N'{userName}';", 0)).Single();

    /// <summary>The ticket's duration once the form has closed, or refused once it shows a field's message.</summary>
    private async Task<string> DurationOutcomeAsync(IPage page, int ticketId)
    {
        var refused = page.Locator(S.EditFieldErrors);
        await Eventually.UntilAsync(
            async () => await page.Locator(S.ActivitySubmit).CountAsync() == 0 || await refused.CountAsync() > 0,
            TimeSpan.FromSeconds(30));
        return await refused.CountAsync() > 0
            ? DurationParity.Refused
            : (await ListAsync("SELECT CONVERT(nvarchar(20), EstimatedDuration) FROM dbo.Tickets WHERE TicketId = @id;", ticketId)).Single();
    }

    private Task<List<string>> DatesAsync(int ticketId) => ListAsync(
        "SELECT CONCAT(CONVERT(nvarchar(10), DueDate, 23), '|', CONVERT(nvarchar(10), TargetDate, 23), '|', CONVERT(nvarchar(10), ResolutionDate, 23)) FROM dbo.Tickets WHERE TicketId = @id;",
        ticketId);

    private static string OfTheYear(string pattern) => pattern.Replace("{0}", $"{CalendarParity.Year}", StringComparison.Ordinal);

    /// <summary>The words given, in their order, with any white space between them and around them.</summary>
    private static Regex Words(params string[] parts) => new($@"^\s*{string.Join(@"\s*", parts.Select(Regex.Escape))}\s*$");

    private async Task OpenEditAsync(IPage page)
    {
        await page.Locator($"{S.TicketActivityButtons}[data-ticket-activity='EditTicketInfo']").ClickAsync();
        await Assertions.Expect(page.Locator(S.ActivitySubmit)).ToHaveCountAsync(1);
        await Assertions.Expect(page.Locator(S.ActivityCommentEditor)).ToBeVisibleAsync();
    }

    private async Task<IPage> TicketPageAsync(string userName, int ticketId, string culture = "en-US")
    {
        var page = await fixture.NewPageAsync();
        await CalendarParity.SetLanguageAsync(page, fixture.BaseUrl, culture);
        await page.GotoAsync("user/sign-in");
        await page.Locator(S.SignInUserNameOrEmail).FillAsync(userName);
        await page.Locator(S.SignInPassword).FillAsync(DemoPassword);
        await page.Locator(S.SignInSubmit).ClickAsync();
        await Assertions.Expect(page).ToHaveURLAsync(fixture.BaseUrl.ToString());
        await Assertions.Expect(page.Locator(S.UserMenuToggle)).ToBeVisibleAsync();
        await page.GotoAsync($"ticket/{ticketId}");
        await Assertions.Expect(page.Locator(S.TicketActivityButtons).First).ToBeVisibleAsync();
        return page;
    }

    private Task AssignAsync(int ticketId, string userName) => ExecuteAsync(
        $"UPDATE dbo.Tickets SET AssignedTo = (SELECT Id FROM dbo.IdentityUsers WHERE UserName = N'{userName}') WHERE TicketId = {ticketId};");

    private async Task<int> TicketIdAsync(string title)
    {
        await using var connection = new SqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT TicketId FROM dbo.Tickets WHERE Title = @value;";
        command.Parameters.AddWithValue("@value", title);
        return (int)(await command.ExecuteScalarAsync())!;
    }

    /// <summary>The events the tests wrote on the ticket, oldest first: the activity's number and who wrote it.</summary>
    private Task<List<string>> EventsAsync(int ticketId) => ListAsync(
        "SELECT CONCAT(e.ForActivity, ' ', u.UserName) FROM dbo.TicketEvents e JOIN dbo.IdentityUsers u ON u.Id = e.EventBy WHERE e.TicketId = @id AND e.ForActivity NOT IN (32768, 65536) ORDER BY e.EventId;",
        ticketId);

    private async Task<List<string>> ListAsync(string sql, int ticketId)
    {
        await using var connection = new SqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddWithValue("@id", ticketId);
        var values = new List<string>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            values.Add(reader.GetString(0));
        }

        return values;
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
