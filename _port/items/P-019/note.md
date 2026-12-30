# Port note: P-019 Application settings

## Item

- **Id**: P-019
- **Name**: Application settings: categories, priorities, ticket types, internal user permissions, default new user roles, default text editor
- **Class**: Port

## Source paths

Here and in Target paths a code span that looks like a path (it holds a / or ends in a file extension, such as Web.config, with its lines if any) is checked as one: it exists, and so do its lines; any other code span is not read as a path.

`TicketDesk/TicketDesk.Web.Client/Controllers/ApplicationSettingsController.cs`
`TicketDesk/TicketDesk.Web.Client/Views/ApplicationSettings/Index.cshtml`
`TicketDesk/TicketDesk.Web.Client/Scripts/ticketdesk/application-settings.js`
`TicketDesk/TicketDesk.Web.Client/Models/Extensions/ApplicationSettingExtensions.cs`
`TicketDesk/TicketDesk.Web.Client/Models/Extensions/ClientSettingExtensions.cs`
`TicketDesk/TicketDesk.Web.Client/Infrastructure/ModelBinders/CommaSeparatedValuesModelBinder.cs`
`TicketDesk/TicketDesk.Domain/Model/ApplicationSettings.cs`
`TicketDesk/TicketDesk.Domain/Model/ApplicaitonSettingsModel/`

## Target paths

`src/Contracts/Tickets/` (ApplicationSettingsContracts.cs until it was split one type per file, 2026-12-17)
`src/Contracts/Users/` (UsersContracts.cs until it was split one type per file, 2026-12-17)
`src/Application/Tickets/Domain/` (TicketsDomain.cs until it was split one type per file, 2026-12-17)
`src/Application/Tickets/Infrastructure/` (TicketsInfrastructure.cs until it was split one type per file, 2026-12-17)
`src/Application/Tickets/Handlers/UpdateApplicationSettings/UpdateApplicationSettingsHandler.cs`
`src/Application/Tickets/Queries/GetApplicationSettings/GetApplicationSettingsQuery.cs`
`src/Application/Users/Queries/GetRoles/GetRolesQuery.cs`
`src/Host/TicketDesk/Api/Controllers/ApplicationSettingsController.cs`
`src/Host/TicketDesk/Client/ClientRegistration.cs`
`src/Host/TicketDesk/Client/Tickets/` (ApplicationSettingsViewModels.cs until it was split one type per file, 2026-12-17)
`src/Host/TicketDesk/Client/Tickets/Pages/ApplicationSettingsPage.razor`
`src/Host/TicketDesk/Client/Tickets/Pages/ApplicationSettingsPage.razor.cs`
`src/Host/TicketDesk/Client/wwwroot/js/application-settings.js`
`src/Host/TicketDesk/Client/wwwroot/js/ticket-editor.js`
`src/Test/Integration/Parity/ApplicationSettingsParityTests.cs`
`src/Test/Integration/Parity/ParitySelectors.cs`
`src/Test/Integration/Tickets/TicketDeskApplicationSettingsApiTests.cs`
`src/Test/Integration/Tickets/TicketDeskApplicationSettingsPageTests.cs`

## Behaviour

| Behaviour | Source | Parity test |
|---|---|---|
| `/admin/application-settings`, from the administrator menu's "Application Settings": title "Application Settings", legend "Application settings", the four panels; the four permissions as stored (demo data: tags on, the rest off); the text editor as stored, Summernote when none is; the three lists as select2 choices in their order; the default new user roles as select2 choices by display name, Pending Approval among them without a remove; every role offered | `TicketDesk/TicketDesk.Web.Client/Controllers/ApplicationSettingsController.cs:36-41`, `TicketDesk/TicketDesk.Web.Client/Views/ApplicationSettings/Index.cshtml`, `TicketDesk/TicketDesk.Web.Client/Scripts/ticketdesk/application-settings.js` | `ApplicationSettingsParityTests.The_page_shows_the_stored_settings` |
| The save stores the permissions, the editor, each list as the select2 choices hold it (an entry removed, one typed and ended by a comma), the roles chosen with TdPendingUsers always among them, and shows the page again at the same address with what was saved | `TicketDesk/TicketDesk.Web.Client/Controllers/ApplicationSettingsController.cs:43-64`, `TicketDesk/TicketDesk.Domain/Model/ApplicaitonSettingsModel/ApplicationSecuritySetting.cs:41-52` | `ApplicationSettingsParityTests.A_save_stores_the_settings_and_shows_the_page_again` |
| The save keeps the other client settings (`DefaultSiteRootUrl`) and the stored default logon domain, which leaves the page (DEV-8) | `TicketDesk/TicketDesk.Web.Client/Controllers/ApplicationSettingsController.cs:56-61` | `TicketDeskApplicationSettingsApiTests.A_save_stores_each_part_and_answers_the_page_again` (API only: the field is not on the port, DEV-8) |
| Administrators only: a help desk user and an internal user are refused the page and the save (the pages' refusal is P-004's, pinned there) | `TicketDesk/TicketDesk.Web.Client/Controllers/ApplicationSettingsController.cs:24-26` | `TicketDeskApplicationSettingsApiTests.A_user_who_is_no_administrator_is_refused` (API only, as P-018's) |

The default roles are offered in the order of the role table's key (the original reads the roles without an order, and its clustered key is a random GUID), which differs between any two databases: the parity test compares the offered roles as a set, and the stored roles as a set.

## Tests

| Parity test | In-process twin | Behaviour |
|---|---|---|
| `ApplicationSettingsParityTests.The_page_shows_the_stored_settings` | `TicketDeskApplicationSettingsPageTests.The_page_shows_the_stored_settings_and_starts_the_lists_on_them` | The page with the stored settings and the lists started on them |
| `ApplicationSettingsParityTests.A_save_stores_the_settings_and_shows_the_page_again` | `TicketDeskApplicationSettingsApiTests.A_save_stores_each_part_and_answers_the_page_again` | The save of every part, TdPendingUsers kept, the logon domain kept (DEV-8), a JSON request (DEV-7) |

The other in-process tests were red in the same run before the port's code (assertion failures on the stubs that compiled): `TicketDeskApplicationSettingsApiTests.The_page_reads_the_stored_settings_and_every_role` (page!.Settings should be the stored form), `TicketDeskApplicationSettingsApiTests.Without_a_stored_editor_the_page_reads_summernote` (null), `TicketDeskApplicationSettingsApiTests.A_user_who_is_no_administrator_is_refused` (OK in place of Forbidden, four cases), `TicketDeskApplicationSettingsPageTests.A_save_sends_the_form_with_the_lists_and_shows_what_was_saved` (no `#IsPagedown`), `TicketDeskApplicationSettingsPageTests.Settings_the_api_cannot_give_fail_the_page` (no exception), `TicketDeskApplicationSettingsClientTests.Each_call_goes_to_its_route_and_its_answer_is_read` (page.Error should be null but was "not yet").

Three in-process tests were written after the code, for the first mutation run's survivors and uncovered lines (75.6%): `TicketDeskApplicationSettingsApiTests.A_save_without_stored_settings_stores_them` (the settings added when none are stored), `TicketDeskApplicationSettingsPageTests.The_lists_script_is_loaded_once_and_stopped_when_the_page_goes` and `TicketDeskApplicationSettingsPageTests.The_lists_are_read_no_more_once_released` (the script module's life). They were not seen red (T-2); the second mutation run, 95.6%, shows each fails without the lines it covers.

One unit test was added after the review, on Central's answer Q-2: `ApplicationSettingsEditorTests.Disposing_the_started_editor_releases_its_module` (a stand-in for the browser module; the page's lists release the module once on dispose). No production code changed, so it could not be seen red (T-2, T-4); the mutation runs of 2026-12-14 12:38 and 12:58 both kill the mutant at `ApplicationSettingsViewModels.cs:71`, which is its proof. The two runs disagree on one mutant only: the null guard at `TicketsDomain.cs:820`, killed at 12:38 (97.8%, 1 survivor) and survived at 12:58 (95.6%, 2 survivors); the evidence holds the second run, the guard accepted as a class (BR-33).

The parity test `ApplicationSettingsParityTests.A_save_stores_the_settings_and_shows_the_page_again` changed after its first reference run: it waits for the save to reach the database before reading it (on the port the page shows the new state before the API answers); the reference gate ran again on it, green. It changed once more after the first feature gate, where a freshly reset port database gave the roles other random keys: the chosen roles' choices show in the order of those keys on both applications, so the test compares them as a set, as it compares the offered roles; the reference gate and the item gate ran again on it, green.

## Flows

| # | Flow | Outcome |
|---|---|---|
| W-1 | Signed in as `admin@example.com`, open the administrator menu (the gears) and choose "Application Settings" | The settings page: tags allowed, priority, owner and assigned not; Summernote chosen; Ticket Types Problem, Question, Request; Categories Software, Hardware, Network; Priorities High, Medium, Low; Default New User Roles Pending Approval, without a remove; the role list offers Pending Approval, Internal User, Help Desk Staff, Administrator |
| W-2 | On the page tick "Allow users to edit priority?", untick tags, choose Pagedown, remove Network from Categories, type `Billing,` in Categories, type `Help` in the roles and press Enter, click Save | The page again at the same address with those values; a new ticket's form (`/ticket/new`) then shows the Markdown editor, its category list Software, Hardware, Billing |
| W-3 | On the page try to remove Pending Approval from the default roles (no remove; Backspace in its input) | Pending Approval stays |
| W-4 | In Priorities drag Low before High and click Save | The page again with Low, High, Medium |
| W-5 | Signed in as `staff@example.com`, open `/admin/application-settings` | The access denied page |

## Deviations

DEV-7, DEV-8, DEV-37

## Proof

- **Reference gate**: Verification green: reference gate (against the original; tests: ApplicationSettingsParityTests).
- **Seen red on the port**: `ApplicationSettingsParityTests.The_page_shows_the_stored_settings` red because the page is missing: Expect(page).ToHaveTitleAsync(expected) failed, Expected pattern: /Application Settings/, Received string: "TicketDesk"; `ApplicationSettingsParityTests.A_save_stores_the_settings_and_shows_the_page_again` red because the page is missing: Expect(locator).ToHaveTextAsync(expected) failed, Locator("#categories + .select2-container li.select2-selection__choice .select2-selection__choice__display"), Expected: ["Software", "Hardware", "Network"], Received: []; `TicketDeskApplicationSettingsPageTests.The_page_shows_the_stored_settings_and_starts_the_lists_on_them` assertion failed: The assertion did not pass within the timeout period, No elements were found that matches the selector '#Permissions_AllowInternalUsersToEditTags'; `TicketDeskApplicationSettingsApiTests.A_save_stores_each_part_and_answers_the_page_again` assertion failed: page.Settings.DefaultRoles should be ["TdInternalUsers", "TdPendingUsers"] but was ["TdInternalUsers"]
- **Item gate**: Verification green: roadmap item gate (integration tests: ApplicationSettingsParityTests, TicketDeskApplicationSettingsApiTests, TicketDeskApplicationSettingsPageTests, TicketDeskApplicationSettingsClientTests).
- **Mutation**: mutation: score 95.6% (killed 43, survived 2, no coverage 0, timeout 0)
- **Flaky**: feature gate failed and passed on an immediate re-run: `NewTicketParityTests.The_markdown_editors_preview_and_edit_tabs_stay_on_the_page`
- **Flaky fixed**: `NewTicketParityTests.The_markdown_editors_preview_and_edit_tabs_stay_on_the_page` fixed in 7e101f6

## Review

- **Verdict**: PARITY, 2026-12-14, artifacts/P-019-parity-report.md
- **Walk-through**: 5 flows EQUIVALENT, 2026-12-14
- **Walk details**: by the parity reviewer, W-1 to W-5 walked on the original and then the port, en-US on both; the logon domain field (DEV-8) and the roles' order (random keys) are no differences. Noted, not counted: a first Backspace in the empty roles input highlights the last choice on the original (select2 3) and removes it at once on the port (select2 4); Pending Approval stays on both (the library's upgrade, BR-30)

## Questions

| # | Question | Answer |
|---|---|---|
| Q-1 | The default new user roles show in the order of the role table's random keys, which differs between the two databases: compare the roles as a set, or pin an order? | Compare as a set, as built; no deviation (Central for the owner, 2026-12-14, decision 01M9T2PS) |
| Q-2 | The page's script module released on dispose survived the mutation check (`ApplicationSettingsViewModels.cs:71`): accept it, or add a test? | Not accepted: as the owner ruled for P-012 (`TicketEditor.cs:120`, 2026-12-12), a unit test with a stand-in for the browser module, `ApplicationSettingsEditorTests.Disposing_the_started_editor_releases_its_module`; no production code changed, so it could not be seen red, and the mutation run is its proof (Central for the owner, 2026-12-14) |
| Q-3 | A first Backspace in the empty roles input removes the last role at once on the port (select2 4) where the original only highlights it: a deviation? | Yes, DEV-37, a Change approved by Central for the owner on 2026-12-14; no code change; Pending Approval stays on both |

## Cost

- **Start**: 2026-12-14 10:10
- **End**: 2026-12-14 11:38
- **Elapsed**: 1h 28m
- **Agent cost**: pending
- **Owner time**: pending

## Lessons for the pack

- A parity test that saves a Blazor WebAssembly form and then reads the database must wait for the save itself: the port's page shows the form's new state before the API has answered, where the original's post has answered by the time its page shows; reading the row right after the page's assertions races the request.
