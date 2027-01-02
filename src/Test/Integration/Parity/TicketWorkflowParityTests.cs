using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.Playwright;
using Shouldly;

namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// Roadmap item P-012: the ticket workflow. Original: <c>TicketDesk.Web.Client/Controllers/TicketActivityController.cs</c> (the activity's
/// form, <c>load-activity</c>, and its post), <c>Views/TicketActivity/</c> (<c>_ActivityForm</c>, <c>_ActivityComment</c>,
/// <c>_ChangeAssignment</c>, <c>_ReOpen</c>, <c>_SupplyMoreInfo</c>), <c>Scripts/ticketdesk/edit-ticket.js</c> (the form opened under the
/// buttons, closed and the ticket shown again after it), <c>TicketDesk.Domain/TicketActionManager.cs</c> (what each activity changes and the
/// event it writes) and <c>TdDomainContext.PrePopulateModifiedTicket</c> (who and when, the subscribers). The form becomes part of the
/// ticket's page and its post a JSON request to the API (DEV-27). Edit (P-013) and Edit Attachments (P-015) are their items'.
/// Each test puts the tickets, their events and their subscribers back as it found them, with the same SQL on both.
/// </summary>
[Collection(ParityGroup.Name)]
public sealed class TicketWorkflowParityTests(ParityFixture fixture) : IAsyncLifetime
{
    private const string DemoPassword = "123456";
    private const string Staff = "staff@example.com";
    private const string Regular = "user@example.com";
    private const string Admin = "admin@example.com";

    private ParitySelectors S => fixture.Selectors;

    public Task InitializeAsync() => ExecuteAsync(
        """
        IF OBJECT_ID(N'dbo.p012_Tickets', N'U') IS NOT NULL DROP TABLE dbo.p012_Tickets;
        SELECT TicketId, TicketStatus, AssignedTo, Owner, Priority, LastUpdateBy, LastUpdateDate, CurrentStatusSetBy, CurrentStatusDate
        INTO dbo.p012_Tickets FROM dbo.Tickets;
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
            UPDATE t SET t.TicketStatus = s.TicketStatus, t.AssignedTo = s.AssignedTo, t.Owner = s.Owner, t.Priority = s.Priority,
                t.LastUpdateBy = s.LastUpdateBy, t.LastUpdateDate = s.LastUpdateDate, t.CurrentStatusSetBy = s.CurrentStatusSetBy,
                t.CurrentStatusDate = s.CurrentStatusDate
            FROM dbo.Tickets t JOIN dbo.p012_Tickets s ON s.TicketId = t.TicketId;
            DROP TABLE dbo.p012_Tickets;
            """);
    }

    /// <summary>
    /// Comment opens its form under the buttons (its label, the HTML editor, the button named as the activity, Cancel); the post writes the
    /// event with its comment, by the user, newest first, closes the form, and records who updated the ticket (<c>AddComment</c>).
    /// </summary>
    [Fact]
    [Trait("Item", "P-012")]
    public async Task A_comment_is_added_to_the_history_and_the_form_closes()
    {
        var id = await TicketIdAsync("Test Ticket A");
        var page = await TicketPageAsync(Staff, id);

        await OpenActivityAsync(page, "AddComment");

        await Assertions.Expect(page.Locator(S.ActivityLabels)).ToHaveTextAsync(["Comment"]);
        await Assertions.Expect(page.Locator(S.ActivitySubmit)).ToHaveTextAsync("Comment");
        await Assertions.Expect(page.Locator(S.ActivityCancel)).ToHaveTextAsync("Cancel");

        await page.Locator(S.ActivityCommentEditor).FillAsync("Looked at it today.");
        await page.Locator(S.ActivitySubmit).ClickAsync();

        await Assertions.Expect(page.Locator(S.TicketEventTitles)).ToHaveTextAsync(["HelpDesk User added comment", "Regular User created the ticket"]);
        await Assertions.Expect(page.Locator(S.TicketEventComments)).ToHaveTextAsync([new Regex(@"^\s*Looked at it today\.\s*$")]);
        await Assertions.Expect(page.Locator(S.ActivitySubmit)).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator(S.TicketHeader).First).ToHaveTextAsync("Active");
        (await EventsAsync(id)).ShouldBe(["1 staff@example.com"]);
        (await ScalarAsync("SELECT u.UserName FROM dbo.Tickets t JOIN dbo.IdentityUsers u ON u.Id = t.LastUpdateBy WHERE t.TicketId = @value;", id.ToString(System.Globalization.CultureInfo.InvariantCulture)))
            .ShouldBe(Staff);
    }

    /// <summary>
    /// What each editor stores as the comment for the same typing: a second line and a bold word by its key. The port's summernote is a later
    /// version (DEV-31), and its JSON request writes a line's end as one character where the original's form post writes two (DEV-27).
    /// </summary>
    [Theory]
    [Trait("Item", "P-012")]
    [Trait("AC", "AC-19")]
    [Trait("Deviation", "DEV-31")]
    [Trait("Deviation", "DEV-27")]
    [InlineData("summernote", "#activityPanel .note-editable", "Looked at it.<p><b>today</b></p>", """<p>Looked at it.</p><p><span style="font-weight: bold;">today</span></p>""")]
    [InlineData("markdown", "#activityPanel #wmd-input-activity", "Looked at it.\n**today**", "Looked at it.\r\n**today**")]
    public async Task A_comment_is_stored_as_it_is_typed_in_each_editor(string kind, string field, string onThePort, string onTheOriginal)
    {
        await ExecuteAsync($$$"""UPDATE dbo.ApplicationSettings SET ClientSettingsJson = N'{"Settings":{"DefaultTextEditorType":"{{{kind}}}"}}';""");
        try
        {
            var id = await TicketIdAsync("Test Ticket A");
            var page = await TicketPageAsync(Staff, id);
            await page.Locator($"{S.TicketActivityButtons}[data-ticket-activity='AddComment']").ClickAsync();
            var editor = page.Locator(field);
            await Assertions.Expect(page.Locator("#activityPanel :is(.note-editable, #wmd-button-row-activity)")).ToHaveCountAsync(1);

            await editor.ClickAsync();
            await editor.PressSequentiallyAsync("Looked at it.");
            await editor.PressAsync("Enter");
            await editor.PressAsync("Control+b");
            await editor.PressSequentiallyAsync("today");
            await page.Locator(S.ActivitySubmit).ClickAsync();

            await Assertions.Expect(page.Locator(S.ActivitySubmit)).ToHaveCountAsync(0);
            (await ListAsync("SELECT Comment FROM dbo.TicketEvents WHERE TicketId = @id AND ForActivity = 1;", id)).ShouldBe([fixture.Application == ParityApplication.Port ? onThePort : onTheOriginal]);
        }
        finally
        {
            await ExecuteAsync("""UPDATE dbo.ApplicationSettings SET ClientSettingsJson = N'{"Settings":{}}';""");
        }
    }

    /// <summary>
    /// An activity whose comment is required (<c>CommentRequired</c> on <c>TicketActivity</c>, checked by the form's script) is not sent
    /// without one: the message shows and nothing is written; Cancel closes the form, and nothing is written either.
    /// </summary>
    [Fact]
    [Trait("Item", "P-012")]
    public async Task A_required_comment_is_asked_for_and_cancel_writes_nothing()
    {
        var id = await TicketIdAsync("Test Ticket A");
        var page = await TicketPageAsync(Staff, id);
        await OpenActivityAsync(page, "AddComment");

        await page.Locator(S.ActivitySubmit).ClickAsync();

        await Assertions.Expect(page.Locator(S.ActivityCommentError)).ToHaveTextAsync("This field is required.");
        await Assertions.Expect(page.Locator(S.ActivitySubmit)).ToHaveCountAsync(1);

        await page.Locator(S.ActivityCancel).ClickAsync();

        await Assertions.Expect(page.Locator(S.ActivitySubmit)).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator(S.TicketEventTitles)).ToHaveTextAsync(["Regular User created the ticket"]);
        (await EventsAsync(id)).ShouldBeEmpty();
    }

    /// <summary>
    /// Another activity opened over a form begins anew: what was typed as the first one's comment is not in it (<c>editTicket.loadActivity</c>
    /// puts the new form in the place of the old one), in each editor.
    /// </summary>
    [Theory]
    [Trait("Item", "P-012")]
    [Trait("AC", "AC-20")]
    [InlineData("summernote", "#activityPanel .note-editable")]
    [InlineData("markdown", "#activityPanel #wmd-input-activity")]
    public async Task Another_activity_opened_over_a_form_begins_with_an_empty_comment(string kind, string field)
    {
        await ExecuteAsync($$$"""UPDATE dbo.ApplicationSettings SET ClientSettingsJson = N'{"Settings":{"DefaultTextEditorType":"{{{kind}}}"}}';""");
        try
        {
            var id = await TicketIdAsync("Test Unassigned Ticket");
            var page = await TicketPageAsync(Staff, id);
            await page.Locator($"{S.TicketActivityButtons}[data-ticket-activity='AddComment']").ClickAsync();
            await Assertions.Expect(page.Locator("#activityPanel :is(.note-editable, #wmd-button-row-activity)")).ToHaveCountAsync(1);
            await page.Locator(field).PressSequentiallyAsync("Meant for the comment.");

            await page.Locator($"{S.TicketActivityButtons}[data-ticket-activity='TakeOver']").ClickAsync();
            await Assertions.Expect(page.Locator(S.ActivitySubmit)).ToHaveTextAsync("Take Over");
            await Assertions.Expect(page.Locator("#activityPanel :is(.note-editable, #wmd-button-row-activity)")).ToHaveCountAsync(1);
            await page.Locator(S.ActivitySubmit).ClickAsync();

            await Assertions.Expect(page.Locator(S.TicketEventTitles)).ToHaveTextAsync(["HelpDesk User has taken over the ticket", "Regular User created the ticket"]);
            await Assertions.Expect(page.Locator(S.TicketEventComments)).ToHaveCountAsync(0);
        }
        finally
        {
            await ExecuteAsync("""UPDATE dbo.ApplicationSettings SET ClientSettingsJson = N'{"Settings":{}}';""");
        }
    }

    /// <summary>
    /// Take Over assigns the ticket to the user, without a comment; the buttons become those of the assignee, and the owner and the
    /// assignee are subscribed (<c>TakeOver</c>, <c>Ticket.EnsureSubscribers</c>).
    /// </summary>
    [Fact]
    [Trait("Item", "P-012")]
    public async Task Take_over_assigns_the_ticket_to_the_user()
    {
        var id = await TicketIdAsync("Test Unassigned Ticket");
        var page = await TicketPageAsync(Staff, id);
        await OpenActivityAsync(page, "TakeOver");
        await Assertions.Expect(page.Locator(S.ActivitySubmit)).ToHaveTextAsync("Take Over");

        await page.Locator(S.ActivitySubmit).ClickAsync();

        await Assertions.Expect(page.Locator(S.TicketEventTitles)).ToHaveTextAsync(["HelpDesk User has taken over the ticket", "Regular User created the ticket"]);
        await Assertions.Expect(page.Locator(S.TicketSummary).Nth(1)).ToHaveTextAsync("Assigned To: HelpDesk User");
        await Assertions.Expect(page.Locator(S.TicketActivityButtons)).ToHaveTextAsync(
            ["Comment", "Request More Info", "Resolve", "Pass", "Give Up", "Force Close", "Edit Attachments", "Edit"]);
        await Assertions.Expect(page.Locator(S.TicketEventComments)).ToHaveCountAsync(0);
        (await SubscribersAsync(id)).ShouldBe([Staff, Regular]);
    }

    /// <summary>
    /// Assign offers the help desk and the priorities, the ticket's own chosen; the event names the user and a changed priority
    /// (<c>ChangeAssignment</c>, <c>_ChangeAssignment.cshtml</c>). Choosing oneself takes the ticket over instead.
    /// </summary>
    [Theory]
    [Trait("Item", "P-012")]
    [InlineData("Admin User", "Assigned To: Admin User", "HelpDesk User assigned the ticket to Admin User at a priority of High")]
    [InlineData("HelpDesk User", "Assigned To: HelpDesk User", "HelpDesk User has taken over the ticket at a priority of High")]
    public async Task Assign_gives_the_ticket_to_the_user_chosen_at_the_priority_chosen(string assignTo, string assignedLine, string eventTitle)
    {
        var id = await TicketIdAsync("Test Unassigned Ticket");
        var page = await TicketPageAsync(Staff, id);
        await OpenActivityAsync(page, "Assign");
        await Assertions.Expect(page.Locator(S.ActivityLabels)).ToHaveTextAsync(["Assigned To", "Priority", "Comment"]);
        await Assertions.Expect(await fixture.OpenChoicesAsync(page, S.ActivityAssignedTo)).ToHaveTextAsync(["Admin User", "HelpDesk User"]);
        await fixture.CloseChoicesAsync(page);
        await Assertions.Expect(await fixture.OpenChoicesAsync(page, S.ActivityPriority)).ToHaveTextAsync(["-- select --", "High", "Medium", "Low"]);
        await fixture.CloseChoicesAsync(page);
        await fixture.ExpectChosenAsync(page, S.ActivityPriority, "Low", "Low");

        await fixture.ChooseAsync(page, S.ActivityAssignedTo, assignTo);
        await fixture.ChooseAsync(page, S.ActivityPriority, "High");
        await page.Locator(S.ActivitySubmit).ClickAsync();

        await Assertions.Expect(page.Locator(S.TicketEventTitles)).ToHaveTextAsync([eventTitle, "Regular User created the ticket"]);
        await Assertions.Expect(page.Locator(S.TicketSummary)).ToHaveTextAsync(["High Priority Hardware Problem", assignedLine, "Owned By: Regular User"]);
    }

    /// <summary>
    /// Request More Info puts the ticket in More Info; its owner then provides the information, which reactivates it by default
    /// (<c>RequestMoreInfo</c>, <c>SupplyMoreInfo</c>, <c>_SupplyMoreInfo.cshtml</c>); the status records who set it.
    /// </summary>
    [Fact]
    [Trait("Item", "P-012")]
    public async Task More_info_is_requested_and_the_owner_provides_it()
    {
        var id = await TicketIdAsync("Test Ticket A");
        var admin = await TicketPageAsync(Admin, id);
        await OpenActivityAsync(admin, "RequestMoreInfo");
        await admin.Locator(S.ActivityCommentEditor).FillAsync("Which printer?");
        await admin.Locator(S.ActivitySubmit).ClickAsync();
        await Assertions.Expect(admin.Locator(S.TicketHeader).First).ToHaveTextAsync("More Info");

        var owner = await TicketPageAsync(Regular, id);
        await Assertions.Expect(owner.Locator(S.TicketActivityButtons)).ToHaveTextAsync(["Provide Info", "Force Close", "Edit Attachments", "Edit"]);
        await OpenActivityAsync(owner, "SupplyMoreInfo");
        await Assertions.Expect(owner.Locator(S.ActivityLabels)).ToHaveTextAsync(["Status", "Comment"]);
        await Assertions.Expect(owner.Locator(S.ActivityCheckbox)).ToBeCheckedAsync();
        await owner.Locator(S.ActivityCommentEditor).FillAsync("The one on the second floor.");
        await owner.Locator(S.ActivitySubmit).ClickAsync();

        await Assertions.Expect(owner.Locator(S.TicketEventTitles)).ToHaveTextAsync(
            ["Regular User has provided more information", "Admin User has requested more information", "Regular User created the ticket"]);
        await Assertions.Expect(owner.Locator(S.TicketHeader).First).ToHaveTextAsync("Active");
        await Assertions.Expect(owner.Locator(S.TicketSidebarValues).Nth(6)).ToHaveTextAsync(new Regex(@"^\s*Regular User\s*$"));
    }

    /// <summary>
    /// Provide Info with the box cleared adds the information and leaves the ticket in More Info (<c>SupplyMoreInfo</c> without
    /// <c>reactivate</c>).
    /// </summary>
    [Fact]
    [Trait("Item", "P-012")]
    public async Task Information_provided_without_reactivating_leaves_more_info()
    {
        var id = await TicketIdAsync("Test Ticket A");
        await ExecuteAsync($"UPDATE dbo.Tickets SET TicketStatus = 1 WHERE TicketId = {id};");
        var page = await TicketPageAsync(Regular, id);
        await OpenActivityAsync(page, "SupplyMoreInfo");

        await page.Locator(S.ActivityCheckbox).UncheckAsync();
        await page.Locator(S.ActivityCommentEditor).FillAsync("More details.");
        await page.Locator(S.ActivitySubmit).ClickAsync();

        await Assertions.Expect(page.Locator(S.TicketEventTitles).First).ToHaveTextAsync("Regular User has provided more information");
        await Assertions.Expect(page.Locator(S.TicketHeader).First).ToHaveTextAsync("More Info");
    }

    /// <summary>
    /// Resolve, then Close by the owner, then Re-open: the ticket is active again and unassigned, also with the box Assign to me checked,
    /// which the original's form posts under another name than its action reads (<c>_ReOpen.cshtml</c>, <c>TicketActivityController.ReOpen</c>).
    /// </summary>
    [Fact]
    [Trait("Item", "P-012")]
    public async Task A_ticket_is_resolved_closed_and_reopened_unassigned()
    {
        var id = await TicketIdAsync("Test Ticket B");
        var page = await TicketPageAsync(Admin, id);

        await OpenActivityAsync(page, "Resolve");
        await page.Locator(S.ActivityCommentEditor).FillAsync("Replaced the cable.");
        await page.Locator(S.ActivitySubmit).ClickAsync();
        await Assertions.Expect(page.Locator(S.TicketHeader).First).ToHaveTextAsync("Resolved");
        await Assertions.Expect(page.Locator(S.TicketActivityButtons)).ToHaveTextAsync(["Pass", "Close", "Re-open", "Give Up"]);

        await OpenActivityAsync(page, "Close");
        await page.Locator(S.ActivitySubmit).ClickAsync();
        await Assertions.Expect(page.Locator(S.TicketHeader).First).ToHaveTextAsync("Closed");
        await Assertions.Expect(page.Locator(S.TicketActivityButtons)).ToHaveTextAsync(["Re-open"]);

        await OpenActivityAsync(page, "ReOpen");
        await Assertions.Expect(page.Locator(S.ActivityLabels)).ToHaveTextAsync(["Status", "Comment"]);
        await Assertions.Expect(page.Locator(S.ActivityCheckbox)).Not.ToBeCheckedAsync();
        await page.Locator(S.ActivityCheckbox).CheckAsync();
        await page.Locator(S.ActivityCommentEditor).FillAsync("It came back.");
        await page.Locator(S.ActivitySubmit).ClickAsync();

        await Assertions.Expect(page.Locator(S.TicketHeader).First).ToHaveTextAsync("Active");
        await Assertions.Expect(page.Locator(S.TicketEventTitles)).ToHaveTextAsync(
            ["Admin User re-opened the ticket", "Admin User closed the ticket", "Admin User resolved the ticket", "Admin User created the ticket"]);
        await Assertions.Expect(page.Locator(S.TicketSummary).Nth(1)).ToHaveTextAsync("Assigned To: Unassigned");
    }

    /// <summary>
    /// The other activities, one step each: what each changes and the event it writes (<c>TicketActionManager</c>). Re-assign offers the
    /// help desk but the assignee, so choosing oneself takes the ticket over.
    /// </summary>
    [Theory]
    [Trait("Item", "P-012")]
    [InlineData(Admin, "Test Ticket B", 0, "GiveUp", null, "Gave up.", "Active", "Assigned To: Unassigned", "Admin User has given up on the ticket")]
    [InlineData(Admin, "Test Ticket B", 0, "Pass", "HelpDesk User", null, "Active", "Assigned To: HelpDesk User", "Admin User passed the ticket to HelpDesk User")]
    [InlineData(Staff, "Test Ticket A", 0, "ReAssign", "HelpDesk User", null, "Active", "Assigned To: HelpDesk User", "HelpDesk User has taken over the ticket")]
    [InlineData(Regular, "Test Unassigned Ticket", 0, "ForceClose", null, "Not needed.", "Closed", "Assigned To: Unassigned", "Regular User closed the ticket by force")]
    [InlineData(Admin, "Test Ticket B", 1, "CancelMoreInfo", null, null, "Active", "Assigned To: Admin User", "Admin User has cancelled the request for more information")]
    public async Task Each_activity_changes_the_ticket_and_writes_its_event(
        string userName, string title, int status, string activity, string? assignTo, string? comment, string statusName, string assignedLine, string eventTitle)
    {
        var id = await TicketIdAsync(title);
        await ExecuteAsync($"UPDATE dbo.Tickets SET TicketStatus = {status} WHERE TicketId = {id};");
        var page = await TicketPageAsync(userName, id);
        await OpenActivityAsync(page, activity);

        if (assignTo is not null)
        {
            await fixture.ChooseAsync(page, S.ActivityAssignedTo, assignTo);
        }

        if (comment is not null)
        {
            await page.Locator(S.ActivityCommentEditor).FillAsync(comment);
        }

        await page.Locator(S.ActivitySubmit).ClickAsync();

        await Assertions.Expect(page.Locator(S.TicketEventTitles).First).ToHaveTextAsync(eventTitle);
        await Assertions.Expect(page.Locator(S.TicketHeader).First).ToHaveTextAsync(statusName);
        await Assertions.Expect(page.Locator(S.TicketSummary).Nth(1)).ToHaveTextAsync(assignedLine);
    }

    /// <summary>
    /// The buttons a user gets are the activities their role and the ticket allow (BR-12, <c>TdDomainSecurityProviderBase.GetValidTicketActivities</c>
    /// over <c>Ticket.GetAvailableActivites</c>): each role on each status, owned and assigned as the row says (<c>me</c>, <c>other</c>, or
    /// nobody); the administrator also gets what the ticket allows its owner. Sorted, since the order is pinned by the other tests.
    /// </summary>
    [Theory]
    [Trait("Item", "P-012")]
    [InlineData(Admin, 0, "other", null, "Comment|Edit|Edit Attachments|Force Close|Take Over|Assign")]
    [InlineData(Admin, 0, "other", "me", "Comment|Edit|Edit Attachments|Force Close|Give Up|Pass|Re-assign|Request More Info|Resolve|Take Over")]
    [InlineData(Admin, 1, "other", "me", "Cancel More Info|Edit|Edit Attachments|Force Close|Give Up|Pass|Provide Info|Re-assign|Take Over")]
    [InlineData(Admin, 2, "other", "other", "Close|Give Up|Pass|Re-assign|Re-open|Take Over")]
    [InlineData(Admin, 3, "other", null, "Re-open")]
    [InlineData(Staff, 1, "other", "other", "Edit Attachments|Provide Info|Re-assign|Take Over")]
    [InlineData(Staff, 2, "me", "other", "Close|Re-assign|Re-open|Take Over")]
    [InlineData(Staff, 3, "other", "me", "Re-open")]
    [InlineData(Regular, 0, "me", null, "Comment|Edit|Edit Attachments|Force Close")]
    [InlineData(Regular, 1, "other", "other", "Edit Attachments|Provide Info")]
    [InlineData(Regular, 2, "me", "other", "Close|Re-open")]
    [InlineData(Regular, 3, "other", null, "Re-open")]
    public async Task The_buttons_are_the_activities_the_role_and_the_ticket_allow(string userName, int status, string owner, string? assignedTo, string buttons)
    {
        var id = await TicketIdAsync("Test Ticket C");
        var other = userName == Regular ? Staff : Regular;
        await ExecuteAsync($"""
            DECLARE @me nvarchar(128) = (SELECT Id FROM dbo.IdentityUsers WHERE UserName = N'{userName}');
            DECLARE @other nvarchar(128) = (SELECT Id FROM dbo.IdentityUsers WHERE UserName = N'{other}');
            UPDATE dbo.Tickets SET TicketStatus = {status},
                Owner = CASE N'{owner}' WHEN N'me' THEN @me ELSE @other END,
                AssignedTo = CASE N'{assignedTo}' WHEN N'me' THEN @me WHEN N'other' THEN @other ELSE NULL END
            WHERE TicketId = {id};
            """);
        var expected = buttons.Split('|').Order(StringComparer.Ordinal).ToArray();

        var page = await TicketPageAsync(userName, id);

        await Assertions.Expect(page.Locator(S.TicketActivityButtons)).ToHaveCountAsync(expected.Length);
        (await page.Locator(S.TicketActivityButtons).AllInnerTextsAsync()).Select(text => text.Trim()).Order(StringComparer.Ordinal).ShouldBe(expected);
    }

    private async Task OpenActivityAsync(IPage page, string activity)
    {
        await page.Locator($"{S.TicketActivityButtons}[data-ticket-activity='{activity}']").ClickAsync();
        await Assertions.Expect(page.Locator(S.ActivitySubmit)).ToHaveCountAsync(1);
        await Assertions.Expect(page.Locator(S.ActivityCommentEditor)).ToBeVisibleAsync();
    }

    private async Task<IPage> TicketPageAsync(string userName, int ticketId)
    {
        var page = await fixture.NewPageAsync();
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

    private async Task<int> TicketIdAsync(string title) =>
        (int)(await ScalarAsync("SELECT TicketId FROM dbo.Tickets WHERE Title = @value;", title))!;

    /// <summary>The events the tests wrote on the ticket, oldest first: the activity's number and who wrote it.</summary>
    private Task<List<string>> EventsAsync(int ticketId) => ListAsync(
        "SELECT CONCAT(e.ForActivity, ' ', u.UserName) FROM dbo.TicketEvents e JOIN dbo.IdentityUsers u ON u.Id = e.EventBy WHERE e.TicketId = @id AND e.ForActivity NOT IN (32768, 65536) ORDER BY e.EventId;",
        ticketId);

    private Task<List<string>> SubscribersAsync(int ticketId) => ListAsync(
        "SELECT u.UserName FROM dbo.TicketSubscribers s JOIN dbo.IdentityUsers u ON u.Id = s.SubscriberId WHERE s.TicketId = @id ORDER BY u.UserName;",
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

    private async Task<object?> ScalarAsync(string sql, string value)
    {
        await using var connection = new SqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddWithValue("@value", value);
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
