using Deque.AxeCore.Playwright;
using Deskizr.Test.Integration.Parity;
using Microsoft.Playwright;
using Shouldly;

namespace Deskizr.Test.Integration.DesignSystem;

/// <summary>
/// Spec DesignSystem: the converted pages with the keyboard alone, on Deskizr only (DEV-55): the walk of the focus over each page of
/// <c>_docs/design-system/pages.json</c> in the demo start, where the focus stands after a navigation, and the dialogs.
/// </summary>
[Collection(ParityGroup.Name)]
public sealed class KeyboardBrowserTests(ParityFixture fixture) : IAsyncLifetime
{
    private const string ResetRequest = "/api/tickets/reset-user-lists";

    public Task InitializeAsync() => DemoDatabase.ExecuteAsync(fixture, DemoDatabase.ForgetListSettings);

    public async Task DisposeAsync()
    {
        await fixture.ClosePagesAsync();
        await DemoDatabase.ExecuteAsync(fixture, DemoDatabase.ForgetListSettings);
    }

    [Theory]
    [Trait("AC", "AC-33")]
    [InlineData(1440)]
    [InlineData(390)]
    public async Task The_keyboard_reaches_every_control_of_each_converted_page_and_shows_where_it_is(int width)
    {
        var faults = await KeyboardWalk.FaultsAsync(fixture, DesignPageRules.Demo, width);

        DesignPages.Opened(DesignPageRules.Demo).ShouldNotBeEmpty();
        faults.ShouldBeEmpty();
    }

    /// <summary>The main heading has the focus on each public page a user comes to through a link, so a screen reader tells the new page.</summary>
    [Theory]
    [Trait("AC", "AC-36")]
    [InlineData("", "[data-dv-part=nav] a[href='/about']", "about", "About TicketDesk 2.5")]
    [InlineData("about", "[data-dv-part=nav] a[href='/']", "", "Welcome to TicketDesk 2.5 (beta)")]
    [InlineData("access-denied", "[data-dv=empty-state] a", "", "Welcome to TicketDesk 2.5 (beta)")]
    [InlineData("", "#loginLink", "user/sign-in", "Sign In")]
    public async Task The_main_heading_has_the_focus_after_a_navigation(string from, string link, string to, string heading)
    {
        var page = await fixture.NewPageAsync();
        await page.GotoAsync(from);

        await page.Locator(link).PressAsync("Enter");

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, to).ToString());
        await Assertions.Expect(page.Locator("h1")).ToHaveTextAsync(heading);
        await Assertions.Expect(page.Locator("h1")).ToBeFocusedAsync();
    }

    /// <summary>
    /// The same for a user who is faster than the API: the navigation stands while the API is still asked who the visitor is, and a link
    /// followed then opens its page, heading and all, only after the answer.
    /// </summary>
    [Fact]
    [Trait("AC", "AC-36")]
    public async Task The_main_heading_has_the_focus_after_a_navigation_before_the_first_page_stands()
    {
        var page = await fixture.NewPageAsync();
        var answer = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await page.RouteAsync("**/api/auth/me", async route =>
        {
            await answer.Task;
            await route.ContinueAsync();
        });
        await page.GotoAsync("");

        await page.Locator("[data-dv-part=nav] a[href='/about']").PressAsync("Enter");
        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "about").ToString());
        await Assertions.Expect(page.Locator("h1")).ToHaveCountAsync(0);
        answer.SetResult();

        await Assertions.Expect(page.Locator("h1")).ToHaveTextAsync("About TicketDesk 2.5");
        await Assertions.Expect(page.Locator("h1")).ToBeFocusedAsync();
    }

    /// <summary>The same on the pages of the own account, which a signed-in user opens by the keyboard from the account's page.</summary>
    [Theory]
    [Trait("AC", "AC-36")]
    [InlineData("account/manage", "main a[href='/account/change-password']", "account/change-password")]
    [InlineData("account/manage", "main a[href='/account/edit-profile']", "account/edit-profile")]
    [InlineData("account/edit-profile", "main a[href='/account/manage']", "account/manage")]
    public async Task The_main_heading_has_the_focus_after_a_navigation_within_the_own_account(string from, string link, string to)
    {
        var page = await new DesignPages(fixture).OpenAsync(new DesignPageRow(from, from, SignIn: true));

        await page.Locator(link).PressAsync("Enter");

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, to).ToString());
        await Assertions.Expect(page.Locator("h1")).ToHaveTextAsync("Manage your account");
        await Assertions.Expect(page.Locator("h1")).ToBeFocusedAsync();
    }

    /// <summary>The same for the ticket lists, from another page and from one list to the next.</summary>
    [Theory]
    [Trait("AC", "AC-36")]
    [InlineData("about", "[data-dv-part=nav] a[href='/tickets']", "tickets")]
    [InlineData("tickets", "main [data-ticket-lists] a[href='/tickets/opentickets']", "tickets/opentickets")]
    public async Task The_main_heading_has_the_focus_after_a_navigation_to_a_ticket_list(string from, string link, string to)
    {
        var page = await OpenAsync(from);

        await page.Locator(link).PressAsync("Enter");

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, to).ToString());
        await Assertions.Expect(page.Locator("h1")).ToHaveTextAsync("Ticket Center");
        await Assertions.Expect(page.Locator("h1")).ToBeFocusedAsync();
    }

    /// <summary>The same for a ticket, whose heading stands only after the API's answer.</summary>
    [Fact]
    [Trait("AC", "AC-36")]
    public async Task The_main_heading_has_the_focus_after_a_navigation_to_a_ticket()
    {
        var page = await OpenAsync("tickets/opentickets");

        await page.Locator("main [data-ticket-list] a[href='/ticket/2']").PressAsync("Enter");

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "ticket/2").ToString());
        await Assertions.Expect(page.Locator("h1")).ToHaveTextAsync("Test Ticket A");
        await Assertions.Expect(page.Locator("h1")).ToBeFocusedAsync();
    }

    /// <summary>The same for a new ticket, whose form stands only after the API's answer.</summary>
    [Fact]
    [Trait("AC", "AC-36")]
    public async Task The_main_heading_has_the_focus_after_a_navigation_to_a_new_ticket()
    {
        var page = await OpenAsync("about");

        await page.Locator("[data-dv-part=nav] a[href='/ticket/new']").PressAsync("Enter");

        await Assertions.Expect(page.Locator(fixture.Selectors.NewTicketHeading)).ToHaveTextAsync("Create new ticket");
        await Assertions.Expect(page.Locator(fixture.Selectors.NewTicketHeading)).ToBeFocusedAsync();
    }

    /// <summary>
    /// A date with the keyboard alone (DEV-60): the arrow down opens its calendar, Escape closes it and writes nothing; on a date typed it
    /// opens there, the arrows move from that day and Enter takes the one they reach; the focus stays in the field.
    /// </summary>
    [Fact]
    [Trait("AC", "AC-33")]
    public async Task A_date_of_a_new_ticket_is_chosen_with_the_keyboard()
    {
        var page = await OpenAsync("ticket/new");
        var date = page.Locator(fixture.Selectors.NewTicketDueDate);
        var today = page.Locator("[data-date-today]");

        await date.PressAsync("ArrowDown");
        await Assertions.Expect(today).ToBeVisibleAsync();
        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(today).ToHaveCountAsync(0);
        await Assertions.Expect(date).ToHaveValueAsync(string.Empty);

        await date.FillAsync("12/10/2026");
        await date.PressAsync("ArrowDown");
        await Assertions.Expect(today).ToBeVisibleAsync();
        await page.Keyboard.PressAsync("ArrowDown");
        await page.Keyboard.PressAsync("ArrowRight");
        await page.Keyboard.PressAsync("Enter");

        await Assertions.Expect(today).ToHaveCountAsync(0);
        await Assertions.Expect(date).ToHaveValueAsync("12/18/2026");
        await Assertions.Expect(date).ToBeFocusedAsync();
    }

    /// <summary>
    /// The tags with the keyboard alone (DEV-60): Enter takes a tag and does not send the form; Alt with an arrow moves the tag that has the
    /// focus, which keeps it, and the browser does not go back to the page before.
    /// </summary>
    [Fact]
    [Trait("AC", "AC-17")]
    [Trait("AC", "AC-33")]
    public async Task The_tags_of_a_new_ticket_are_given_and_moved_with_the_keyboard()
    {
        var page = await OpenAsync("ticket/new");
        var tags = page.Locator(fixture.Selectors.NewTicketTags);
        var field = page.Locator(fixture.Selectors.NewTicketTagInput);

        await field.PressSequentiallyAsync("one two,three");
        await field.PressAsync("Enter");
        await Assertions.Expect(tags).ToHaveTextAsync(["one", "two", "three"]);
        await Assertions.Expect(page.Locator(fixture.Selectors.FieldValidationErrors)).ToHaveCountAsync(0);

        await field.PressAsync("Alt+ArrowLeft");
        await Assertions.Expect(tags).ToHaveTextAsync(["one", "three", "two"]);
        await Assertions.Expect(tags.Nth(1).Locator("button")).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Alt+ArrowLeft");
        await Assertions.Expect(tags).ToHaveTextAsync(["three", "one", "two"]);
        await page.Keyboard.PressAsync("Alt+ArrowLeft");
        await Assertions.Expect(tags.Nth(0).Locator("button")).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Enter");

        await Assertions.Expect(tags).ToHaveTextAsync(["one", "two"]);
        await Assertions.Expect(field).ToBeFocusedAsync();
        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "ticket/new").ToString());
    }

    /// <summary>
    /// The formatted editor with the keyboard alone: Tab leaves it, its buttons are reached and used with Enter, and a list of choices
    /// and the help open and close with Escape. The page asks for no file of Bootstrap and for the build of the editor that needs none (AC-19).
    /// </summary>
    [Fact]
    [Trait("AC", "AC-19")]
    [Trait("AC", "AC-33")]
    public async Task The_formatted_editor_is_used_and_left_with_the_keyboard()
    {
        var page = await OpenAsync("about");
        var asked = new System.Collections.Concurrent.ConcurrentBag<string>();
        page.Request += (_, request) => asked.Add(new Uri(request.Url).AbsolutePath);
        await page.GotoAsync("ticket/new");
        var editor = page.Locator(fixture.Selectors.NewTicketHtmlEditor);
        await Assertions.Expect(editor).ToHaveAccessibleNameAsync("Details");

        await editor.PressSequentiallyAsync("It smokes ");
        await page.Locator("main .note-btn-bold").PressAsync("Enter");
        await page.Keyboard.TypeAsync("badly");
        await Assertions.Expect(editor.Locator("b")).ToHaveTextAsync("badly");
        await editor.PressAsync("Tab");
        await Assertions.Expect(editor).Not.ToBeFocusedAsync();
        (await editor.InnerTextAsync()).Trim().ShouldBe("It smokes badly");

        var style = page.Locator("main .note-style > .note-btn-group > .note-btn, main .note-style > .note-btn").First;
        await style.PressAsync("Enter");
        await Assertions.Expect(page.Locator("main .note-style .note-dropdown-menu")).ToBeVisibleAsync();
        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(page.Locator("main .note-style .note-dropdown-menu")).ToBeHiddenAsync();
        await Assertions.Expect(style).ToBeFocusedAsync();

        var help = page.Locator("main .note-modal.open");
        await page.Locator("main .note-toolbar .note-btn[aria-label=Help]").PressAsync("Enter");
        await Assertions.Expect(help).ToBeVisibleAsync();
        await EditorSettledAsync(page);
        await Assertions.Expect(help).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(help).ToHaveCountAsync(0);
        await Assertions.Expect(editor).ToBeFocusedAsync();
        await page.Keyboard.TypeAsync(" today");
        (await editor.InnerTextAsync()).Trim().ShouldBe("It smokes badly today");

        asked.Where(file => file.Contains("/lib/bootstrap", StringComparison.Ordinal)).ShouldBeEmpty();
        asked.Where(file => file.Contains("/lib/summernote/summernote", StringComparison.Ordinal)).Order(StringComparer.Ordinal)
            .ShouldBe(["/lib/summernote/summernote-lite.min.css", "/lib/summernote/summernote-lite.min.js"]);
    }

    /// <summary>
    /// The formatted editor's question for a link with the keyboard alone: its field takes the focus and keeps it, Escape leaves the text as it
    /// was and Enter writes the link, and either gives the focus back to the text. The browser writes the space typed last as a non-breaking one.
    /// </summary>
    [Theory]
    [Trait("AC", "AC-33")]
    [InlineData("Escape", "See")]
    [InlineData("Enter", "See the manual")]
    public async Task The_formatted_editor_s_link_question_keeps_the_focus_and_gives_it_back(string key, string text)
    {
        var page = await OpenAsync("ticket/new");
        var editor = page.Locator(fixture.Selectors.NewTicketHtmlEditor);
        var question = page.Locator("main .note-modal.open");
        await editor.PressSequentiallyAsync("See ");

        await page.Locator("main .note-toolbar .note-btn[aria-label^=Link]").PressAsync("Enter");
        await Assertions.Expect(question).ToBeVisibleAsync();
        await EditorSettledAsync(page);
        await Assertions.Expect(question.Locator(".note-link-url")).ToBeFocusedAsync();
        await page.Keyboard.TypeAsync("https://example.com/manual");
        await page.Keyboard.PressAsync("Shift+Tab");
        await Assertions.Expect(question.Locator(".note-link-text")).ToBeFocusedAsync();
        await page.Keyboard.TypeAsync("the manual");
        await page.Keyboard.PressAsync(key);

        await Assertions.Expect(question).ToHaveCountAsync(0);
        await EditorSettledAsync(page);
        await Assertions.Expect(editor).ToBeFocusedAsync();
        (await editor.InnerTextAsync()).Trim().ShouldBe(text);
    }

    /// <summary>Tab goes from the formatted editor to the next field and Shift and Tab back into it, and neither types anything.</summary>
    [Fact]
    [Trait("AC", "AC-19")]
    [Trait("AC", "AC-33")]
    public async Task Tab_goes_from_the_formatted_editor_to_the_next_field_and_back_and_types_nothing()
    {
        var page = await OpenAsync("ticket/new");
        var editor = page.Locator(fixture.Selectors.NewTicketHtmlEditor);
        await editor.PressSequentiallyAsync("It smokes");
        var typed = await editor.InnerHTMLAsync();

        await page.Keyboard.PressAsync("Tab");
        await Assertions.Expect(page.Locator(fixture.Selectors.NewTicketOwner)).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Shift+Tab");
        await Assertions.Expect(editor).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Shift+Tab");
        await Assertions.Expect(page.Locator("main .note-toolbar .note-btn[aria-label=Help]")).ToBeFocusedAsync();

        (await editor.InnerHTMLAsync()).ShouldBe(typed);
    }

    /// <summary>
    /// The new ticket with the Markdown editor, which the demo start does not show: the same rules as every page, in light and dark, the walk of the
    /// focus, and its Preview and Edit tabs with the keyboard (AC-19).
    /// </summary>
    [Theory]
    [Trait("AC", "AC-19")]
    [Trait("AC", "AC-28")]
    [Trait("AC", "AC-33")]
    [InlineData("light", 1440)]
    [InlineData("dark", 390)]
    public async Task The_markdown_editor_keeps_the_rules_of_every_page(string mode, int width)
    {
        await DemoDatabase.ExecuteAsync(fixture, """UPDATE dbo.ApplicationSettings SET ClientSettingsJson = N'{"Settings":{"DefaultTextEditorType":"markdown"}}';""");
        try
        {
            var page = await new DesignPages(fixture).OpenAsync(new DesignPageRow("ticket/new", "ticket/new", SignIn: true), mode, width);
            await Assertions.Expect(page.Locator("#wmd-button-row-ticketDetails")).ToHaveCountAsync(1);

            (await page.Locator("main").RunAxe()).Violations.Select(violation => violation.Id).ShouldBeEmpty();
            (await DesignPages.ReadAsync(page)).DocumentWidth.ShouldBeLessThanOrEqualTo(width);
            (await KeyboardWalk.WalkAsync(page)).ShouldBeEmpty();
            (await page.Locator("main .wmd-button").EvaluateAllAsync<int>("buttons => buttons.filter(button => button.querySelector('svg')).length")).ShouldBe(12);

            await page.Locator(fixture.Selectors.NewTicketMarkdownEditor).FillAsync("Some **bold** text");
            await page.Locator(fixture.Selectors.MarkdownPreviewTab).PressAsync("Enter");
            await Assertions.Expect(page.Locator("#wmd-preview-ticketDetails strong")).ToBeVisibleAsync();
            (await page.Locator("main").RunAxe()).Violations.Select(violation => violation.Id).ShouldBeEmpty();
            await page.Locator(fixture.Selectors.MarkdownEditTab).PressAsync("Enter");
            await Assertions.Expect(page.Locator(fixture.Selectors.NewTicketMarkdownEditor)).ToHaveValueAsync("Some **bold** text");
            await Assertions.Expect(page.Locator(fixture.Selectors.NewTicketMarkdownEditor)).ToBeVisibleAsync();
        }
        finally
        {
            await DemoDatabase.ExecuteAsync(fixture, """UPDATE dbo.ApplicationSettings SET ClientSettingsJson = N'{"Settings":{}}';""");
        }
    }

    /// <summary>
    /// The forms of a ticket's activities, which the page test does not open, with the same rules as every page: each kind of form opened with
    /// Enter, in light and dark, its walk of the focus, and Cancel with Enter.
    /// </summary>
    [Theory]
    [Trait("AC", "AC-20")]
    [Trait("AC", "AC-28")]
    [Trait("AC", "AC-33")]
    [Trait("AC", "AC-37")]
    [InlineData("ReAssign", 0, "light", 1440)]
    [InlineData("ReAssign", 0, "dark", 390)]
    [InlineData("SupplyMoreInfo", 1, "dark", 1440)]
    [InlineData("SupplyMoreInfo", 1, "light", 390)]
    [InlineData("ModifyAttachments", 0, "light", 390)]
    [InlineData("EditTicketInfo", 0, "light", 1440)]
    [InlineData("EditTicketInfo", 0, "dark", 390)]
    public async Task An_activity_s_form_keeps_the_rules_of_every_page(string activity, int status, string mode, int width)
    {
        await DemoDatabase.ExecuteAsync(fixture, $"UPDATE dbo.Tickets SET TicketStatus = {status} WHERE TicketId = 2;");
        try
        {
            var page = await new DesignPages(fixture).OpenAsync(new DesignPageRow("ticket/2", "ticket/2", SignIn: true), mode, width);
            await page.Locator($"{fixture.Selectors.TicketActivityButtons}[data-ticket-activity='{activity}']").PressAsync("Enter");
            await Assertions.Expect(page.Locator(fixture.Selectors.ActivityCommentEditor)).ToBeVisibleAsync();

            (await DesignPages.ScanAsync(page, mode)).ShouldBeEmpty();
            DesignPageRules.OfPage("/ticket/2", await DesignPages.ReadAsync(page)).ShouldBeEmpty();
            (await KeyboardWalk.WalkAsync(page)).ShouldBeEmpty();
            await page.Locator(fixture.Selectors.ActivityCancel).PressAsync("Enter");

            await Assertions.Expect(page.Locator("#activityPanel form")).ToHaveCountAsync(0);
        }
        finally
        {
            await DemoDatabase.ExecuteAsync(fixture, "UPDATE dbo.Tickets SET TicketStatus = 0 WHERE TicketId = 2;");
        }
    }

    /// <summary>The same for a search from the top bar, from another page and from the results of an earlier search.</summary>
    [Theory]
    [Trait("AC", "AC-36")]
    [InlineData("about")]
    [InlineData("search?term=kaleidoscope")]
    public async Task The_main_heading_has_the_focus_after_a_search(string from)
    {
        var page = await OpenAsync(from);

        await page.Locator(fixture.Selectors.QuickSearchInput).FillAsync("ticket");
        await page.Locator(fixture.Selectors.QuickSearchInput).PressAsync("Enter");

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(fixture.BaseUrl, "search?term=ticket").ToString());
        await Assertions.Expect(page.Locator("h1")).ToHaveTextAsync("Search");
        await Assertions.Expect(page.Locator("h1")).ToBeFocusedAsync();
    }

    /// <summary>Enter on a column's title sorts by it, Shift and Enter adds a column, and the focus stays on the title.</summary>
    [Fact]
    [Trait("AC", "AC-11")]
    public async Task A_list_is_sorted_by_one_and_by_two_columns_with_the_keyboard()
    {
        var page = await OpenAsync("tickets/opentickets");
        var titles = page.Locator(fixture.Selectors.TicketListHeaderLinks);

        await titles.Nth(1).PressAsync("Enter");
        await Assertions.Expect(titles)
            .ToHaveTextAsync(["ID", "Title[1]", "Status", "Owner", "Assigned", "Type", "Category", "Priority", "Target", "Due", "Created", "Updated"]);
        await Assertions.Expect(titles.Nth(1)).ToBeFocusedAsync();

        await titles.Nth(2).PressAsync("Shift+Enter");
        await Assertions.Expect(titles)
            .ToHaveTextAsync(["ID", "Title[1]", "Status[2]", "Owner", "Assigned", "Type", "Category", "Priority", "Target", "Due", "Created", "Updated"]);
        await Assertions.Expect(titles.Nth(2)).ToBeFocusedAsync();
    }

    /// <summary>The page chosen in the pager keeps the focus, though the items around it change.</summary>
    [Fact]
    [Trait("AC", "AC-11")]
    [Trait("AC", "AC-33")]
    public async Task The_page_chosen_with_the_keyboard_keeps_the_focus()
    {
        var page = await OpenAsync("tickets/opentickets");

        await page.Locator(fixture.Selectors.TicketListPager).Locator("button", new() { HasTextRegex = new("^2$") }).PressAsync("Enter");

        await Assertions.Expect(page.Locator(fixture.Selectors.TicketListPager)).ToHaveTextAsync(["«", "1", "2"]);
        await Assertions.Expect(page.Locator(fixture.Selectors.TicketListCurrentPage)).ToHaveTextAsync("2");
        await Assertions.Expect(page.Locator(fixture.Selectors.TicketListCurrentPage)).ToBeFocusedAsync();
    }

    /// <summary>
    /// The reset's question: the focus goes in and stays in, Escape and Cancel send nothing, and the focus is back on the button that
    /// opened it. The dialog keeps the rules of the buttons (AC-37).
    /// </summary>
    [Theory]
    [Trait("AC", "AC-35")]
    [Trait("AC", "AC-37")]
    [InlineData(null)]
    [InlineData("Cancel")]
    public async Task The_reset_s_question_takes_the_focus_keeps_it_and_gives_it_back(string? button)
    {
        var page = await OpenAsync("tickets/opentickets");
        var asked = new System.Collections.Concurrent.ConcurrentBag<string>();
        page.Request += (_, request) => asked.Add(new Uri(request.Url).AbsolutePath);
        var opener = page.Locator(fixture.Selectors.ResetListsLink);
        var dialog = page.Locator("[role=dialog]");

        await opener.PressAsync("Enter");
        await Assertions.Expect(dialog).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator("[role=dialog] button:focus")).ToHaveCountAsync(1);
        DesignPageRules.OfButtons(await DesignPages.ReadAsync(page, "[role=dialog]")).ShouldBeEmpty();
        (await KeyboardWalk.OfDialogAsync(page)).ShouldBeEmpty();

        await (button is null ? page.Keyboard.PressAsync("Escape") : dialog.GetByRole(AriaRole.Button, new() { Name = button }).PressAsync("Enter"));

        await Assertions.Expect(dialog).ToHaveCountAsync(0);
        await Assertions.Expect(opener).ToBeFocusedAsync();
        asked.ShouldNotContain(ResetRequest);
    }

    /// <summary>
    /// Waits until the formatted editor has done what it put off when it opened or closed a dialog: its library goes on after a dialog through jQuery's
    /// deferred calls, which run in the order they were asked, so one asked now runs after them.
    /// </summary>
    private static async Task EditorSettledAsync(IPage page) =>
        await page.EvaluateAsync("() => new Promise(done => window.jQuery.Deferred().resolve().then(() => done()))");

    /// <summary>The page at the address, opened by the demo administrator.</summary>
    private Task<IPage> OpenAsync(string address) => new DesignPages(fixture).OpenAsync(new DesignPageRow(address, address, SignIn: true));
}
