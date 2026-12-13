# Port note: P-013 Edit ticket info: title, details, project, type, category, priority, tags, owner and assigned, for internal users only as the application permissions allow

## Item

- **Id**: P-013
- **Name**: Edit ticket info: title, details, project, type, category, priority, tags, owner and assigned, for internal users only as the application permissions allow
- **Class**: Port

## Source paths

Here and in Target paths a code span that looks like a path (it holds a / or ends in a file extension, such as Web.config, with its lines if any) is checked as one: it exists, and so do its lines; any other code span is not read as a path.

`TicketDesk/TicketDesk.Domain/TicketActionManager.cs:113-230`, `TicketDesk/TicketDesk.Web.Client/Controllers/TicketActivityController.cs:42-63`, `TicketDesk/TicketDesk.Web.Client/Controllers/TicketActivityController.cs:110-134`, `TicketDesk/TicketDesk.Web.Client/Controllers/TicketActivityController.cs:277-302`, `TicketDesk/TicketDesk.Web.Client/Views/TicketActivity/_EditTicketInfo.cshtml`, `TicketDesk/TicketDesk.Web.Client/Views/TicketActivity/_ActivityForm.cshtml`, `TicketDesk/TicketDesk.Web.Client/Models/Extensions/TicketExtensions.cs:89-176`, `TicketDesk/TicketDesk.Web.Client/Scripts/ticketdesk/edit-ticket.js:183-206`, `TicketDesk/TicketDesk.Web.Client/Infrastructure/Filters/LocalizationFilter.cs`, `TicketDesk/TicketDesk.Domain/Model/Ticket.cs:40-238`, `TicketDesk/TicketDesk.Domain/Model/Ticket.cs:295-300`, `TicketDesk/TicketDesk.Domain/TdDomainContext.cs:319-353`, `TicketDesk/TicketDesk.Domain/Infrastructure/TdDomainSecurityProviderBase.cs:62-120`, `TicketDesk/TicketDesk.Domain/Model/Ticket.cs:330-336`

The original as it runs: the reference run's Reset with demo data and its Start, Edit used in a browser on 2026-12-13 as the demo user staff at example.com on Test Ticket A (assigned to that user for the purpose): an unchanged Edit, a full Edit, an empty title, a duration `2.5`, then `2,5`, and typed dates; and through the parity tests (6 of 6 green on the original on their first run).

What the original showed that its code does not say at first sight, and that the port follows:

- The durations are bound before the original's culture filter runs (`LocalizationFilter` is an action filter; MVC binds an action's parameters first), so they are read in the server's own culture: on this machine (fr-BE) `2.5` is refused with `The value '2.5' is invalid.` under its field and `2,5` is read as 2.5; the change line then writes it in the visitor's culture (`2.5`). The port reads them in the API's own culture at start (`ServerCultureSetting`), and the parity tests use whole numbers, which read the same in every culture.
- An emptied title (or type, category, details) fails the entity validation of the save: a server error, the form stays as typed, no message, nothing saved.
- An empty date posted as `""` equals the form's own empty date, so no line is written for it; a date that does not read as one is listed as typed and the date is kept.
- The tags' rows after a changed tag list (`TicketDesk/TicketDesk.Domain/TdDomainContext.cs:336-350`): rows of tags no longer listed are removed, each row still listed gets a second one, a tag added gets no row (its `Where` keeps the names already present).
- The old owner is subscribed besides the new owner and the assignee (`Ticket.Owner`'s setter keeps `PreviousOwner`).

## Target paths

API: `src/Host/TicketDesk/Api/Controllers/TicketController.cs` (the form's query with the user's help desk role; the post answers 400 with its fields), `src/Host/TicketDesk/Api/ApiErrorMapping.cs` (an error of several fields), `src/Host/TicketDesk/Api/Program.cs` (`ServerCultureSetting`)

Application: `src/Application/Tickets/Domain/TicketsDomain.cs` (`TicketWorkflow.Edit`, `TicketWorkflow.ShortDate`, `TicketWorkflow.Record`, `TicketEdit`, `TicketEditTexts`, `TicketEditOutcome`, `ServerCultureSetting`, `ITicketRepository.ProjectNameAsync` and `SettingsAsync`, `TicketActivityNames.TryParse`), `src/Application/Tickets/Handlers/PerformTicketActivity/PerformTicketActivityHandler.cs` (`EditAsync`), `src/Application/Tickets/Queries/GetTicketActivityForm/GetTicketActivityFormQuery.cs` (`EditAsync`), `src/Application/Tickets/Infrastructure/TicketsInfrastructure.cs` (`TicketRepository`)

Contracts: `src/Contracts/Tickets/TicketsContracts.cs` (`TicketEditFormDto`, `TicketEditValues`, `TicketActivityFormDto.Edit`, `TicketActivityValues.Edit`, `GetTicketActivityForm.IsHelpDeskUser`)

Client: `src/Host/TicketDesk/Client/Tickets/Pages/TicketPage.razor` (Edit's fields), `src/Host/TicketDesk/Client/Tickets/TicketViewModel.cs` (`TicketEditInput`, `EditErrors`, the editors started and stopped), `src/Host/TicketDesk/Client/Tickets/TicketServiceDelegate.cs` (`EditTicketAsync`)

Tests: `src/Test/Integration/Parity/TicketEditParityTests.cs`, `src/Test/Integration/Parity/ParitySelectors.cs`, `src/Test/Integration/Tickets/TicketDeskTicketEditApiTests.cs`, `src/Test/Integration/Tickets/TicketDeskTicketEditPageTests.cs` (with `TicketDeskTicketEditClientTests`), `src/Test/Unit/Tickets/TicketEditTests.cs`, `src/Test/Integration/Tickets/TicketDeskTicketActivityApiTests.cs` (its 404 row now names Edit Attachments, DEV-32); the mutation evidence `_port/items/P-013/mutation-P-013.md`

## Behaviour

Each observable behaviour of the source, with the parity test that pins it.

| Behaviour | Source | Parity test |
|---|---|---|
| Edit opens its form under the buttons: the project list when there is more than one project, the title, the type and category lists, the priority list where allowed, Affects Customer (not read by the action), the tags where allowed, the three dates as short dates, the two durations, the details in the ticket's own editor, the owners where allowed, then the comment and the button Edit | `TicketDesk/TicketDesk.Web.Client/Views/TicketActivity/_EditTicketInfo.cshtml`, `TicketDesk/TicketDesk.Web.Client/Models/Extensions/TicketExtensions.cs:89-176` | `TicketEditParityTests.The_form_of_a_help_desk_user_shows_the_ticket_as_it_is` |
| Each value that differs is set and listed after the comment under Changes:, in the original's order (Title, Project, Details, Tags, Priority, the three dates, Type, Category, the two durations, Owner), from and to for those it names; the tags' rows and the subscribers as the save leaves them | `TicketDesk/TicketDesk.Domain/TicketActionManager.cs:137-227`, `TicketDesk/TicketDesk.Domain/TdDomainContext.cs:319-353` | `TicketEditParityTests.Every_change_is_saved_and_listed_in_the_event` |
| Cancel writes nothing; an Edit that changes nothing writes its event with an empty list | `TicketDesk/TicketDesk.Domain/TicketActionManager.cs:137-142` | `TicketEditParityTests.Cancel_writes_nothing_and_an_unchanged_edit_lists_no_change` |
| A value the save refuses changes nothing and keeps the form: an emptied title without a message, a duration that is no number with the binding's message under its field | `TicketDesk/TicketDesk.Web.Client/Controllers/TicketActivityController.cs:277-302`, `TicketDesk/TicketDesk.Domain/Model/Ticket.cs:40-238` | `TicketEditParityTests.A_form_the_save_refuses_stays_and_nothing_is_saved` |
| BR-12: the priority list and its change for the help desk or with `AllowInternalUsersToEditPriority`; the tags and their change for the help desk or with `AllowInternalUsersToEditTags`; the owners list for the help desk or with `AllowInternalUsersToSetOwner`, the owner changed by the help desk only; Edit used only by the owner or the assignee of an open ticket (an administrator also as the owner), refused otherwise and to a pending user | `TicketDesk/TicketDesk.Domain/TicketActionManager.cs:163-172`, `TicketDesk/TicketDesk.Domain/TicketActionManager.cs:220-224`, `TicketDesk/TicketDesk.Web.Client/Models/Extensions/TicketExtensions.cs:149-176`, `TicketDesk/TicketDesk.Domain/Model/Ticket.cs:330-336` | `TicketEditParityTests.An_internal_user_edits_what_the_permissions_allow` (the default permissions), and on the API `TicketDeskTicketEditApiTests.The_form_offers_what_the_role_and_the_permissions_allow`, `TicketDeskTicketEditApiTests.Each_permission_decides_whether_its_field_changes`, `TicketDeskTicketEditApiTests.Edit_is_allowed_only_to_the_owner_or_the_assignee_of_an_open_ticket` |

## Tests

Every test of the item: each parity test, its in-process twin, and the behaviour both pin, with its DEV-n when it carries one (the DEV listed under Deviations). The Seen red line names each of them.

| Parity test | In-process twin | Behaviour |
|---|---|---|
| `TicketEditParityTests.The_form_of_a_help_desk_user_shows_the_ticket_as_it_is` | `TicketDeskTicketEditApiTests.The_form_of_a_help_desk_user_holds_the_ticket_and_its_lists` | The form's values and lists |
| `TicketEditParityTests.The_form_of_a_help_desk_user_shows_the_ticket_as_it_is` | `TicketDeskTicketEditPageTests.Edit_shows_the_ticket_in_its_fields_and_sends_what_was_changed` | The fields on the page, the editors started, the values sent |
| `TicketEditParityTests.The_form_of_a_help_desk_user_shows_the_ticket_as_it_is` | `TicketEditTests.A_date_shows_as_its_short_date` | A date as the form shows it |
| `TicketEditParityTests.Every_change_is_saved_and_listed_in_the_event` | `TicketDeskTicketEditApiTests.Every_change_is_saved_and_listed_in_the_event` | The event's list, the values saved, the tags' rows, the subscribers |
| `TicketEditParityTests.Every_change_is_saved_and_listed_in_the_event` | `TicketEditTests.Each_field_changed_is_set_and_listed` | Each field's line and value |
| `TicketEditParityTests.Every_change_is_saved_and_listed_in_the_event` | `TicketEditTests.The_tags_rows_follow_the_original_save` | The tags' rows |
| `TicketEditParityTests.Every_change_is_saved_and_listed_in_the_event` | `TicketEditTests.The_new_owner_the_old_owner_and_the_assignee_are_subscribed` | The subscribers |
| `TicketEditParityTests.Every_change_is_saved_and_listed_in_the_event` | `TicketDeskTicketEditClientTests.Edit_takes_the_activity_route_and_reads_a_refusal_by_field` | The client's route, its JSON and a refusal by field |
| `TicketEditParityTests.Cancel_writes_nothing_and_an_unchanged_edit_lists_no_change` | `TicketDeskTicketEditApiTests.Values_as_they_are_list_nothing_and_a_date_that_is_none_is_listed_but_not_set` | No change listed; a date that is none; all tags removed |
| `TicketEditParityTests.A_form_the_save_refuses_stays_and_nothing_is_saved` | `TicketDeskTicketEditApiTests.A_value_the_save_refuses_changes_nothing` | 400, the duration's message at its field, nothing saved |
| `TicketEditParityTests.A_form_the_save_refuses_stays_and_nothing_is_saved` | `TicketEditTests.What_the_save_refuses_is_invalid` | What the entity validation refuses |
| `TicketEditParityTests.A_form_the_save_refuses_stays_and_nothing_is_saved` | `TicketEditTests.Values_at_their_limits_are_saved` | The limits it accepts |
| `TicketEditParityTests.An_internal_user_edits_what_the_permissions_allow` | `TicketDeskTicketEditApiTests.The_form_offers_what_the_role_and_the_permissions_allow` | BR-12: the form by role and permission |
| `TicketEditParityTests.An_internal_user_edits_what_the_permissions_allow` | `TicketDeskTicketEditApiTests.Each_permission_decides_whether_its_field_changes` | BR-12: each permission against its field |
| `TicketEditParityTests.An_internal_user_edits_what_the_permissions_allow` | `TicketDeskTicketEditApiTests.Edit_is_allowed_only_to_the_owner_or_the_assignee_of_an_open_ticket` | BR-12: who may use Edit, with the refused cases |
| `TicketEditParityTests.An_internal_user_edits_what_the_permissions_allow` | `TicketEditTests.The_role_and_the_permissions_decide_what_changes` | The role and the permissions in the domain |
| `TicketEditParityTests.An_internal_user_edits_what_the_permissions_allow` | `TicketDeskTicketEditPageTests.The_fields_the_form_does_not_show_are_not_sent` | The fields not shown are not sent |

## Flows

Both applications started on their demo data in their first state: the original by `node _port/reference/reset.mjs --demo` and `node _port/reference/start.mjs`; the port by the Project settings' Human check in demo mode (`node _tools/port.mjs reset`, `node _tools/port.mjs start --demo`). Each flow signs in with the demo password 123456, in a browser whose language is US English, and opens the ticket from the ticket center. The durations are typed as whole numbers (the original reads them in the server's culture). The flows run in this order on the same data.

| # | Flow | Outcome |
|---|---|---|
| W-1 | As `admin@example.com`, open Test Ticket A, click Edit; check the form; change the title; click Cancel | The form under the buttons: Project (-- select --, Default, NullSoft; Default chosen), Title Test Ticket A, Type Problem, Category Software, Priority Low, Affects Customer unchecked, Tags test and moretest, the three dates empty, the durations empty, the details in the Markdown editor, Owner (Admin User, HelpDesk User, Regular User; Regular User chosen), Comment, the button Edit and Cancel. After Cancel the form closes and nothing is written |
| W-2 | As `admin@example.com`, open Test Ticket A, click Edit: choose NullSoft, type the title Printer jams, choose Request, Network and High, remove the tag moretest and add printer, type 3 and 1 as the durations, replace the details, choose HelpDesk User as owner, type a comment, click Edit | The form closes; the header reads Printer jams, the project NullSoft, the tags test and printer, the summary High Priority Network Request, Owned By: HelpDesk User; Activity shows Admin User modified ticket with the comment, then Changes: Title, Project: from "Default" to "NullSoft", Details, Tags, Priority: from "Low" to "High", Type: from "Problem" to "Request", Category: from "Software" to "Network", Estimated Duration: from "" to "3", Actual Duration: from "" to "1", Owner: from "Regular User" to "HelpDesk User" |
| W-3 | As `admin@example.com`, open Test Ticket B, click Edit, then Edit without changing anything | Admin User modified ticket, with Changes: and nothing under it; the ticket is as it was |
| W-4 | As `admin@example.com`, open Test Ticket D, click Edit: clear the title and click Edit; then type the title back, type abc as the estimated duration and click Edit | First the form stays as typed, without a message, and nothing is written; then the form stays with The value 'abc' is invalid. under the estimated duration, and nothing is written |
| W-5 | As `user@example.com`, open Test Ticket C, click Edit; check the form; type the title My printer jams, add the tag printer, click Edit | The form has no priority and no owner (the default permissions); then Regular User modified ticket with Changes: Title, Tags; the tags test, moretest and printer |

## Deviations

DEV-27 (approved, port-wide): the form is part of the ticket's page and its post a JSON request to the API (`POST /api/ticket/{id}/activity/EditTicketInfo`); where the original's save fails with a server error, the API answers 400 without a field, and the page keeps the form without a message, as the original's does.

DEV-32 (approved): with this item Edit's form comes; the API's 404 row of P-012 for an activity it does not port now names Edit Attachments only (`TicketDeskTicketActivityApiTests.A_ticket_or_an_activity_that_does_not_exist_is_not_found`).

No parity test carries a deviation.

## Proof

- **Reference gate**: Verification green: reference gate (against the original; tests: TicketEditParityTests).
- **Seen red on the port**: `TicketEditParityTests.The_form_of_a_help_desk_user_shows_the_ticket_as_it_is` red because the page is missing: Expect(locator).ToHaveCountAsync(expected) failed Locator("#activityPanel button[type=submit]") Expected: 1 Received: 0; `TicketEditParityTests.Every_change_is_saved_and_listed_in_the_event` red because the page is missing: Expect(locator).ToHaveCountAsync(expected) failed Locator("#activityPanel button[type=submit]") Expected: 1 Received: 0; `TicketEditParityTests.Cancel_writes_nothing_and_an_unchanged_edit_lists_no_change` red because the page is missing: Expect(locator).ToHaveCountAsync(expected) failed Locator("#activityPanel button[type=submit]") Expected: 1 Received: 0; `TicketEditParityTests.A_form_the_save_refuses_stays_and_nothing_is_saved` red because the page is missing: Expect(locator).ToHaveCountAsync(expected) failed Locator("#activityPanel button[type=submit]") Expected: 1 Received: 0; `TicketEditParityTests.An_internal_user_edits_what_the_permissions_allow` red because the page is missing: Expect(locator).ToHaveCountAsync(expected) failed Locator("#activityPanel button[type=submit]") Expected: 1 Received: 0; `TicketDeskTicketEditApiTests.The_form_of_a_help_desk_user_holds_the_ticket_and_its_lists` assertion failed: response.StatusCode should be HttpStatusCode.OK but was HttpStatusCode.NotFound; `TicketDeskTicketEditPageTests.Edit_shows_the_ticket_in_its_fields_and_sends_what_was_changed` assertion failed: Texts(cut, "#activityPanel label.control-label") should be ["Project", "Title", "Type", "Category", "Priority", "Tags", "Due Date", "Target Date", "Resolution Date", "Estimated Duration", "Actual Duration", "Details", "Owner", "Comment"] but was ["Comment"]; `TicketEditTests.A_date_shows_as_its_short_date` assertion failed: TicketWorkflow.ShortDate(…, EnUs) should be "12/24/2026" but was ""; `TicketDeskTicketEditApiTests.Every_change_is_saved_and_listed_in_the_event` assertion failed: response.StatusCode should be HttpStatusCode.NoContent but was HttpStatusCode.NotFound; `TicketEditTests.Each_field_changed_is_set_and_listed` assertion failed: outcome should be TicketEditOutcome.Done but was TicketEditOutcome.Refused (each row); `TicketEditTests.The_tags_rows_follow_the_original_save` assertion failed: the rows should be "test,test" but were "moretest,test" (each row its own); `TicketEditTests.The_new_owner_the_old_owner_and_the_assignee_are_subscribed` assertion failed: ticket.TicketSubscribers.Select(subscriber => subscriber.SubscriberId) should be [owner, me, assignee] but was [owner]; `TicketDeskTicketEditClientTests.Edit_takes_the_activity_route_and_reads_a_refusal_by_field` assertion failed: refused.Errors should be [["EstimatedDuration" => "The value 'abc' is invalid."]] but was []; `TicketDeskTicketEditApiTests.Values_as_they_are_list_nothing_and_a_date_that_is_none_is_listed_but_not_set` assertion failed: response.StatusCode should be HttpStatusCode.OK but was HttpStatusCode.NotFound; `TicketDeskTicketEditApiTests.A_value_the_save_refuses_changes_nothing` assertion failed: response.StatusCode should be HttpStatusCode.OK but was HttpStatusCode.NotFound; `TicketEditTests.What_the_save_refuses_is_invalid` assertion failed: Edit(ticket, edit, new TicketActivityUser(Me, false, true), None) should be TicketEditOutcome.Invalid but was TicketEditOutcome.Refused; `TicketEditTests.Values_at_their_limits_are_saved` assertion failed: Edit(…) should be TicketEditOutcome.Done but was TicketEditOutcome.Refused; `TicketDeskTicketEditApiTests.The_form_offers_what_the_role_and_the_permissions_allow` assertion failed: response.StatusCode should be HttpStatusCode.OK but was HttpStatusCode.NotFound; `TicketDeskTicketEditApiTests.Each_permission_decides_whether_its_field_changes` assertion failed: response.StatusCode should be HttpStatusCode.OK but was HttpStatusCode.NotFound; `TicketDeskTicketEditApiTests.Edit_is_allowed_only_to_the_owner_or_the_assignee_of_an_open_ticket` assertion failed: response.StatusCode should be HttpStatusCode.NoContent but was HttpStatusCode.NotFound (each row; the refused rows should be Forbidden but were NotFound); `TicketEditTests.The_role_and_the_permissions_decide_what_changes` assertion failed: Edit(…) should be TicketEditOutcome.Done but was TicketEditOutcome.Refused; `TicketDeskTicketEditPageTests.The_fields_the_form_does_not_show_are_not_sent` assertion failed: Texts(cut, "#activityPanel label.control-label") should be ["Title", "Type", "Category", "Due Date", "Target Date", "Resolution Date", "Estimated Duration", "Actual Duration", "Details", "Comment"] but was ["Comment"]
- **Item gate**: Verification green: roadmap item gate (integration tests: TicketEditParityTests, TicketDeskTicketEditApiTests, TicketDeskTicketEditPageTests, TicketDeskTicketEditClientTests, TicketDeskTicketActivityApiTests, TicketDeskTicketActivityPageTests, TicketDeskTicketActivityClientTests, TicketWorkflowParityTests).
- **Mutation**: mutation: score 100% (killed 194, survived 0, no coverage 0, timeout 0)

The run, 2026-12-13, from the item's base `ba38759`. The reference gate was green on the original on its first run (6 of 6). On the port, before its code, the five parity tests were red on the missing form (the Edit button opened no form), and the twins were red on stubs (the contracts, a domain `Edit` that refuses everything and a `ShortDate` that shows nothing, a service delegate that answers no error), each on an assertion as the Seen red line says.

Red otherwise on the stubs, and so not listed under Tests: `TicketEditTests.Values_as_they_are_are_listed_as_no_change` and `TicketEditTests.A_date_that_is_none_is_listed_and_not_set` with `Sequence contains no elements` (no event written); `TicketDeskTicketEditPageTests.A_refused_edit_keeps_the_form_with_the_field_messages` on the missing duration field (`ElementNotFoundException`); `TicketEditTests.Edit_where_it_is_not_allowed_changes_nothing` passed on the stub, which refuses everything (it pins the refusal; the mutation check shows it can fail).

After the code, three faults of the tests' setup, not of their assertions, were repaired: the subscriber unit test's user was neither the owner nor the assignee, so Edit was refused (the assignee now edits); the API test of who may use Edit posted project 0, and then no owner and no tags, which the original's save refuses as well (it now posts the ticket's own); the page test built its 400 answer without the client's JSON context. The first item gate was red on one parity test, `TicketEditParityTests.Cancel_writes_nothing_and_an_unchanged_edit_lists_no_change`, a fault of the port: Cancel awaited the editors' stop with the form still set, a render in that gap started the editors again on the form being removed, the Markdown editor failed on its missing preview and the page's error boundary replaced the ticket. The view model now keeps the page from starting the editors while the form closes; the item gate then ran again, green (Unit 329, Architecture 20, Integration 189).

The first mutation check (96.9%, killed 188, survived 5, no coverage 1) was red on a mutant without coverage. Its mutants each named a case no test held, and five tests were written after the code, so not seen red (T-2; the next run shows each can fail): `TicketDeskTicketEditApiTests.Another_activity_s_form_holds_no_edit_fields`, `TicketDeskTicketEditApiTests.A_ticket_without_tags_offers_none`, `TicketDeskTicketEditPageTests.A_ticket_without_a_priority_sends_an_empty_one`, `TicketDeskTicketEditPageTests.The_editors_are_not_started_again_while_the_form_closes` (the restart the parity test of Cancel found), and `TicketDeskTicketEditPageTests.Edit_s_editors_are_stopped_once` (after the second run, 99.5%, left one survivor at `TicketViewModel.cs:225`); and the assertion of `TicketDeskTicketEditApiTests.A_value_the_save_refuses_changes_nothing` on the 400's body was made stronger (each refusal's exact errors, the keyless one included). The third run killed every mutant (`_port/items/P-013/mutation-P-013.md`). The item gate ran again: green (Unit 329, Architecture 20, Integration 194). The feature gate then ran once: green (Unit 329, Architecture 20, Integration 740, the format check).

What the port does not carry over, none of which a user sees: after a refused post the original renders its whole form again (the comment emptied, the project list gone since `PerformTicketAction` does not set `IsMultiProject`), while the port keeps the form as typed; the date pickers are the newer bootstrap-datepicker of P-011 Q-1. Assigned To is not a field of the original's Edit form (`_EditTicketInfo.cshtml` has none, the action takes none), though the roadmap row names it: assignment is P-012's.

## Review

- **Verdict**: PARITY, 2026-12-13, artifacts/P-013-parity-report.md
- **Walk-through**: 5 flows EQUIVALENT, 2026-12-13

## Questions

A bare `Q-3` is this note's own question or the roadmap's; a question of another artefact is named with that artefact before its id, `inventory Q-12` or `reference run Q-5`, never put in backticks.

| # | Question | Recommended answer | Answer | Date |
|---|---|---|---|---|
| Q-1 | The approved roadmap row of P-013 names "owner and assigned" among Edit's fields, but the original's Edit has no Assigned To field (`TicketDesk/TicketDesk.Web.Client/Views/TicketActivity/_EditTicketInfo.cshtml` has none, and `TicketDesk/TicketDesk.Web.Client/Controllers/TicketActivityController.cs:277-302` takes none); assignment is the Assign and Reassign activities of P-012. A verify job (01M9R1390WXQ2B81WFE143V110) found P-013 not in line with the row. Is the row's "assigned" to be read as covered by P-012? | Yes: follow the original (BR-1). Assigned To stays out of Edit's form and is covered by P-012's Assign, Reassign and Take Over activities; the row's wording is corrected by the owner. Alternative: add Assigned To to Edit as a Change deviation, which the original does not have | open | |

## Cost

- **Start**: 2026-12-13 13:51
- **End**: 2026-12-13 16:09
- **Elapsed**: 2h 18m
- **Agent cost**: pending
- **Owner time**: pending

## Lessons for the pack

- An original that binds an action's parameters before an action filter sets the culture reads its numbers in the server's culture: a parity test types whole numbers, and the port reads them in the API's own culture at start, as the original's server does.
- A Blazor page whose view model starts browser editors after a render must not start them again while it closes the form: a stop awaited in the browser lets a render run in between.
- A Blazor `textarea` that a script takes over gets its first text as its `value` attribute; child text is not rendered as its value.
