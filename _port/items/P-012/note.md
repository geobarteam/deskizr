# Port note: P-012 Ticket workflow: the 15 activities on a ticket, allowed by status, owner or assignee and role, comment required where the original requires it, each writing its ticket event

## Item

- **Id**: P-012
- **Name**: Ticket workflow: the 15 activities on a ticket, allowed by status, owner or assignee and role, comment required where the original requires it, each writing its ticket event
- **Class**: Port

## Source paths

Here and in Target paths a code span that looks like a path (it holds a / or ends in a file extension, such as Web.config, with its lines if any) is checked as one: it exists, and so do its lines; any other code span is not read as a path.

`TicketDesk/TicketDesk.Domain/TicketActionManager.cs`, `TicketDesk/TicketDesk.Web.Client/Controllers/TicketActivityController.cs`, `TicketDesk/TicketDesk.Web.Client/Views/TicketActivity/_ActivityForm.cshtml`, `TicketDesk/TicketDesk.Web.Client/Views/TicketActivity/_ActivityComment.cshtml`, `TicketDesk/TicketDesk.Web.Client/Views/TicketActivity/_ChangeAssignment.cshtml`, `TicketDesk/TicketDesk.Web.Client/Views/TicketActivity/_ReOpen.cshtml`, `TicketDesk/TicketDesk.Web.Client/Views/TicketActivity/_SupplyMoreInfo.cshtml`, `TicketDesk/TicketDesk.Web.Client/Scripts/ticketdesk/edit-ticket.js:24-44`, `TicketDesk/TicketDesk.Web.Client/Scripts/ticketdesk/edit-ticket.js:100-160`, `TicketDesk/TicketDesk.Web.Client/Scripts/ticketdesk/edit-ticket.js:183-228`, `TicketDesk/TicketDesk.Domain/Model/TicketActivity.cs`, `TicketDesk/TicketDesk.Domain/Model/Extensions/TicketActivityExtensions.cs`, `TicketDesk/TicketDesk.Domain/Model/Ticket.cs:206-234`, `TicketDesk/TicketDesk.Domain/Model/Ticket.cs:295-309`, `TicketDesk/TicketDesk.Domain/Model/TicketEvent.cs`, `TicketDesk/TicketDesk.Domain/Localization/TicketTextUtility.cs:30-49`, `TicketDesk/TicketDesk.Domain/TdDomainContext.cs:319-353`, `TicketDesk/TicketDesk.Domain/Infrastructure/TdDomainSecurityProviderBase.cs:62-120`, `TicketDesk/TicketDesk.Web.Client/Models/Extensions/TicketExtensions.cs:89-147`

The original as it runs: the reference run's Reset with demo data and its Start, each activity used in a browser signed in as the demo users on 2026-12-12 through the parity tests (13 of 13 green on the original).

## Target paths

API: `src/Host/TicketDesk/Api/Controllers/TicketController.cs` (`GET` and `POST /api/ticket/{id}/activity/{activity}`)

Application: `src/Application/Tickets/Domain/TicketsDomain.cs` (`TicketWorkflow`, `TicketActivityNames`, `TicketActivityUser`, `TicketActivityChange`, `DescribeTicketActivity`, `ITicketRepository.FindAsync`), `src/Application/Tickets/Handlers/PerformTicketActivity/PerformTicketActivityHandler.cs`, `src/Application/Tickets/Queries/GetTicketActivityForm/GetTicketActivityFormQuery.cs`, `src/Application/Tickets/Queries/GetTicket/GetTicketQuery.cs` (the buttons' labels shared), `src/Application/Tickets/Infrastructure/TicketsInfrastructure.cs` (`TicketRepository.FindAsync`)

Contracts: `src/Contracts/Tickets/TicketsContracts.cs` (`GetTicketActivityForm`, `TicketActivityFormDto`, `TicketActivityValues`, `PerformTicketActivity`, the two routes of `ITicketApi`)

Client: `src/Host/TicketDesk/Client/Tickets/Pages/TicketPage.razor` (the form under the buttons), `src/Host/TicketDesk/Client/Tickets/TicketViewModel.cs`, `src/Host/TicketDesk/Client/Tickets/TicketServiceDelegate.cs`, `src/Host/TicketDesk/Client/Tickets/TicketEditor.cs` (`ICommentEditor`, `CommentEditor`), `src/Host/TicketDesk/Client/wwwroot/js/ticket-editor.js` (`startComment`, `readComment`, `stopComment`), `src/Host/TicketDesk/Client/ClientRegistration.cs`

Tests: `src/Test/Integration/Parity/TicketWorkflowParityTests.cs`, `src/Test/Integration/Parity/ParitySelectors.cs`, `src/Test/Integration/Tickets/TicketDeskTicketActivityApiTests.cs`, `src/Test/Integration/Tickets/TicketDeskTicketActivityPageTests.cs` (with `TicketDeskCommentEditorTests` and `TicketDeskTicketActivityClientTests`), `src/Test/Unit/Tickets/TicketWorkflowTests.cs`; the mutation evidence `_port/items/P-012/mutation-P-012.md`

## Behaviour

Each observable behaviour of the source, with the parity test that pins it.

| Behaviour | Source | Parity test |
|---|---|---|
| An activity's button opens its form under the buttons: its fields, the comment in the editor of the settings, the button named as the activity, Cancel; the post closes the form and shows the ticket again | `TicketDesk/TicketDesk.Web.Client/Views/TicketActivity/_ActivityForm.cshtml`, `TicketDesk/TicketDesk.Web.Client/Scripts/ticketdesk/edit-ticket.js:24-44` | `TicketWorkflowParityTests.A_comment_is_added_to_the_history_and_the_form_closes` |
| Comment writes its event with the comment, by the user, newest first, and records who updated the ticket | `TicketDesk/TicketDesk.Domain/TicketActionManager.cs:68-78`, `TicketDesk/TicketDesk.Domain/TdDomainContext.cs:319-326` | `TicketWorkflowParityTests.A_comment_is_added_to_the_history_and_the_form_closes` |
| The comment is required for Comment, Provide Info, Request More Info, Resolve, Re-open, Give Up and Force Close, checked by the form only: the message shows and nothing is written; Cancel writes nothing | `TicketDesk/TicketDesk.Domain/Model/TicketActivity.cs`, `TicketDesk/TicketDesk.Web.Client/Scripts/ticketdesk/edit-ticket.js:100-160` | `TicketWorkflowParityTests.A_required_comment_is_asked_for_and_cancel_writes_nothing` |
| Take Over assigns the ticket to the user; the owner and the assignees, new and before, are subscribed | `TicketDesk/TicketDesk.Domain/TicketActionManager.cs:339-362`, `TicketDesk/TicketDesk.Domain/Model/Ticket.cs:295-309` | `TicketWorkflowParityTests.Take_over_assigns_the_ticket_to_the_user` |
| Assign, Re-assign and Pass offer the help desk but the assignee and the priorities with the ticket's own; a changed priority is set and named in the event; choosing oneself is Take Over | `TicketDesk/TicketDesk.Domain/TicketActionManager.cs:364-393`, `TicketDesk/TicketDesk.Web.Client/Views/TicketActivity/_ChangeAssignment.cshtml` | `TicketWorkflowParityTests.Assign_gives_the_ticket_to_the_user_chosen_at_the_priority_chosen`, `TicketWorkflowParityTests.Each_activity_changes_the_ticket_and_writes_its_event` |
| Request More Info sets More Info; Provide Info reactivates unless its box is cleared; Cancel More Info sets Active; a change of status records who set it | `TicketDesk/TicketDesk.Domain/TicketActionManager.cs:86-98`, `TicketDesk/TicketDesk.Domain/TicketActionManager.cs:282-294`, `TicketDesk/TicketDesk.Domain/TicketActionManager.cs:323-337`, `TicketDesk/TicketDesk.Domain/TdDomainContext.cs:327-335` | `TicketWorkflowParityTests.More_info_is_requested_and_the_owner_provides_it`, `TicketWorkflowParityTests.Information_provided_without_reactivating_leaves_more_info`, `TicketWorkflowParityTests.Each_activity_changes_the_ticket_and_writes_its_event` |
| Resolve, Close and Force Close set their status; Re-open sets Active and leaves the ticket unassigned, also with its box checked (the box posts as `reactivate`, which the action does not read); Give Up unassigns | `TicketDesk/TicketDesk.Domain/TicketActionManager.cs:100-111`, `TicketDesk/TicketDesk.Domain/TicketActionManager.cs:232-257`, `TicketDesk/TicketDesk.Domain/TicketActionManager.cs:296-321`, `TicketDesk/TicketDesk.Web.Client/Views/TicketActivity/_ReOpen.cshtml`, `TicketDesk/TicketDesk.Web.Client/Controllers/TicketActivityController.cs:237-244` | `TicketWorkflowParityTests.A_ticket_is_resolved_closed_and_reopened_unassigned`, `TicketWorkflowParityTests.Each_activity_changes_the_ticket_and_writes_its_event` |
| An activity the ticket's state and the user's role do not allow is refused and writes nothing (BR-12: every role against every activity, with the refused cases) | `TicketDesk/TicketDesk.Domain/TicketActionManager.cs:395-402`, `TicketDesk/TicketDesk.Domain/Infrastructure/TdDomainSecurityProviderBase.cs:62-120`, `TicketDesk/TicketDesk.Web.Client/Controllers/TicketActivityController.cs:277-302` | `TicketWorkflowParityTests.Each_activity_changes_the_ticket_and_writes_its_event` (the buttons a user gets), and on the API `TicketDeskTicketActivityApiTests.Each_role_may_use_an_activity_only_where_the_ticket_allows_it` |

## Tests

Every test of the item: each parity test, its in-process twin, and the behaviour both pin, with its DEV-n when it carries one (the DEV listed under Deviations). The Seen red line names each of them.

| Parity test | In-process twin | Behaviour |
|---|---|---|
| `TicketWorkflowParityTests.A_comment_is_added_to_the_history_and_the_form_closes` | `TicketDeskTicketActivityApiTests.A_comment_is_written_as_an_event_by_the_user` | The comment's event, by the user, and who updated the ticket |
| `TicketWorkflowParityTests.A_comment_is_added_to_the_history_and_the_form_closes` | `TicketDeskTicketActivityClientTests.The_activity_calls_take_their_routes_and_read_the_answers` | The client's routes, JSON and the refusal |
| `TicketWorkflowParityTests.A_required_comment_is_asked_for_and_cancel_writes_nothing` | `TicketWorkflowTests.The_comment_is_required_for_the_activities_that_say_so` | Which activities require a comment |
| `TicketWorkflowParityTests.Take_over_assigns_the_ticket_to_the_user` | `TicketWorkflowTests.The_owner_and_the_assignees_old_and_new_are_subscribed` | The subscribers after a change of assignment |
| `TicketWorkflowParityTests.Assign_gives_the_ticket_to_the_user_chosen_at_the_priority_chosen` | `TicketWorkflowTests.A_changed_priority_is_set_and_described` | A changed priority set and named |
| `TicketWorkflowParityTests.Assign_gives_the_ticket_to_the_user_chosen_at_the_priority_chosen` | `TicketWorkflowTests.Assigning_oneself_takes_the_ticket_over` | Choosing oneself is Take Over |
| `TicketWorkflowParityTests.Assign_gives_the_ticket_to_the_user_chosen_at_the_priority_chosen` | `TicketDeskTicketActivityApiTests.The_form_of_an_activity_offers_what_it_needs` | The form's users, priorities and comment rule |
| `TicketWorkflowParityTests.More_info_is_requested_and_the_owner_provides_it` | `TicketWorkflowTests.A_change_of_status_records_who_set_it_and_when` | Who set the status, and when |
| `TicketWorkflowParityTests.Information_provided_without_reactivating_leaves_more_info` | `TicketWorkflowTests.Each_activity_sets_the_status_and_the_assignee` | Each activity's status and assignee |
| `TicketWorkflowParityTests.A_ticket_is_resolved_closed_and_reopened_unassigned` | `TicketDeskTicketActivityApiTests.Pass_names_the_user_and_the_priority_and_subscribes_both_assignees` | The events described with the user and the priority, the status set by |
| `TicketWorkflowParityTests.Each_activity_changes_the_ticket_and_writes_its_event` | `TicketDeskTicketActivityApiTests.Each_role_may_use_an_activity_only_where_the_ticket_allows_it` | Every role against every activity (BR-12) |
| `TicketWorkflowParityTests.Each_activity_changes_the_ticket_and_writes_its_event` | `TicketDeskTicketActivityApiTests.A_ticket_or_an_activity_that_does_not_exist_is_not_found` | 404 with its problem details |

## Flows

Both applications started on their demo data in their first state: the original by `node _port/reference/reset.mjs --demo` and `node _port/reference/start.mjs`; the port by the Project settings' Human check in demo mode (`node _tools/port.mjs reset`, `node _tools/port.mjs start --demo`). Each flow signs in with the demo password 123456 and opens the ticket from the ticket center. Each flow starts on the demo data as Reset leaves it.

| # | Flow | Outcome |
|---|---|---|
| W-1 | As `staff@example.com`, open Test Ticket A, click Comment; check the form; click Comment with the editor empty; type a comment and click Comment | The form under the buttons: the label Comment, the HTML editor, the button Comment and Cancel. Empty: This field is required. and nothing written. Then the form closes and Activity shows HelpDesk User added comment with the comment, above Regular User created the ticket; Updated By HelpDesk User |
| W-2 | As `staff@example.com`, open Test Ticket A, click Comment, then Cancel | The form closes; nothing is written |
| W-3 | As `staff@example.com`, open Test Unassigned Ticket, click Assign; check the lists; choose Admin User and High; click Assign | Assigned To lists Admin User and HelpDesk User; Priority lists -- select --, High, Medium, Low with Low chosen. Then Assigned To: Admin User, High Priority Hardware Problem, and the event HelpDesk User assigned the ticket to Admin User at a priority of High |
| W-4 | As `staff@example.com`, open Test Unassigned Ticket, click Take Over, then Take Over | Assigned To: HelpDesk User; the event HelpDesk User has taken over the ticket; the buttons Comment, Request More Info, Resolve, Pass, Give Up, Force Close, Edit Attachments, Edit; Subscribers HelpDesk User and Regular User |
| W-5 | As `admin@example.com`, open Test Ticket A, Request More Info with a comment; then as `user@example.com` open Test Ticket A, Provide Info with the box Reactivate Ticket checked and a comment | More Info, then for the owner the buttons Provide Info, Force Close, Edit Attachments, Edit; after Provide Info: Active, Status By Regular User, the event Regular User has provided more information |
| W-6 | As `admin@example.com`, open Test Ticket B: Resolve with a comment, Close, then Re-open with Assign to me? checked and a comment | Resolved with the buttons Pass, Close, Re-open, Give Up; Closed with Re-open only; then Active and Assigned To: Unassigned, the events Admin User re-opened, closed, resolved the ticket |
| W-7 | As `admin@example.com`, open Test Ticket B: Give Up with a comment; Pass to HelpDesk User. As `staff@example.com`, open Test Ticket A: Re-assign to HelpDesk User. As `user@example.com`, open Test Unassigned Ticket: Force Close with a comment | Give Up: Unassigned, Admin User has given up on the ticket. Pass: Assigned To: HelpDesk User, Admin User passed the ticket to HelpDesk User. Re-assign to oneself: HelpDesk User has taken over the ticket. Force Close: Closed, Regular User closed the ticket by force |

## Deviations

DEV-27 (approved, port-wide): the form is part of the ticket's page and its post a JSON request to the API; where the original's `CheckSecurity` refuses an activity and shows the form again, the API answers 403 and the page keeps the form open. No user reaches it, since the buttons are only those the ticket allows. No item deviation.

## Proof

- **Reference gate**: Verification green: reference gate (against the original; tests: TicketWorkflowParityTests).
- **Seen red on the port**: `TicketWorkflowParityTests.A_comment_is_added_to_the_history_and_the_form_closes` red because the page is missing: Expect(locator).ToHaveCountAsync(expected) failed Locator("#activityPanel button[type=submit]") Expected: 1 Received: 0; `TicketWorkflowParityTests.A_required_comment_is_asked_for_and_cancel_writes_nothing` red because the page is missing: Expect(locator).ToHaveCountAsync(expected) failed Locator("#activityPanel button[type=submit]") Expected: 1 Received: 0; `TicketWorkflowParityTests.Take_over_assigns_the_ticket_to_the_user` red because the page is missing: Expect(locator).ToHaveCountAsync(expected) failed Locator("#activityPanel button[type=submit]") Expected: 1 Received: 0; `TicketWorkflowParityTests.Assign_gives_the_ticket_to_the_user_chosen_at_the_priority_chosen` red because the page is missing: Expect(locator).ToHaveCountAsync(expected) failed Locator("#activityPanel button[type=submit]") Expected: 1 Received: 0; `TicketWorkflowParityTests.More_info_is_requested_and_the_owner_provides_it` red because the page is missing: Expect(locator).ToHaveCountAsync(expected) failed Locator("#activityPanel button[type=submit]") Expected: 1 Received: 0; `TicketWorkflowParityTests.Information_provided_without_reactivating_leaves_more_info` red because the page is missing: Expect(locator).ToHaveCountAsync(expected) failed Locator("#activityPanel button[type=submit]") Expected: 1 Received: 0; `TicketWorkflowParityTests.A_ticket_is_resolved_closed_and_reopened_unassigned` red because the page is missing: Expect(locator).ToHaveCountAsync(expected) failed Locator("#activityPanel button[type=submit]") Expected: 1 Received: 0; `TicketWorkflowParityTests.Each_activity_changes_the_ticket_and_writes_its_event` red because the page is missing: Expect(locator).ToHaveCountAsync(expected) failed Locator("#activityPanel button[type=submit]") Expected: 1 Received: 0; `TicketDeskTicketActivityApiTests.A_comment_is_written_as_an_event_by_the_user` assertion failed: response.StatusCode should be HttpStatusCode.NoContent but was HttpStatusCode.NotFound; `TicketDeskTicketActivityClientTests.The_activity_calls_take_their_routes_and_read_the_answers` assertion failed: form.Error should be null but was "Not ported yet."; `TicketWorkflowTests.The_comment_is_required_for_the_activities_that_say_so` assertion failed: TicketWorkflow.Activities.Where(TicketWorkflow.IsCommentRequired) should be [AddComment, SupplyMoreInfo, RequestMoreInfo, Resolve, ReOpen, GiveUp, ForceClose] but was []; `TicketWorkflowTests.The_owner_and_the_assignees_old_and_new_are_subscribed` assertion failed: ticket.TicketSubscribers.Select(subscriber => subscriber.SubscriberId) should be [owner, other, me] but was [owner]; `TicketWorkflowTests.A_changed_priority_is_set_and_described` assertion failed: ticket.Priority should be "High" but was "Low" (the row that changes it); `TicketWorkflowTests.Assigning_oneself_takes_the_ticket_over` assertion failed: ticket.AssignedTo should be "me" but was null; `TicketDeskTicketActivityApiTests.The_form_of_an_activity_offers_what_it_needs` assertion failed: response.StatusCode should be HttpStatusCode.OK but was HttpStatusCode.NotFound; `TicketWorkflowTests.A_change_of_status_records_who_set_it_and_when` assertion failed: ticket.CurrentStatusSetBy, ticket.CurrentStatusDate should be (me, 12-12-26 10:30:00 +01:00) but was (owner, 01-12-26 08:00:00 +01:00); `TicketWorkflowTests.Each_activity_sets_the_status_and_the_assignee` assertion failed: done should be True but was False; `TicketDeskTicketActivityApiTests.Pass_names_the_user_and_the_priority_and_subscribes_both_assignees` assertion failed: (pass.StatusCode, resolve.StatusCode) should be (NoContent, NoContent) but was (NotFound, NotFound); `TicketDeskTicketActivityApiTests.Each_role_may_use_an_activity_only_where_the_ticket_allows_it` assertion failed: response.StatusCode should be HttpStatusCode.NoContent but was HttpStatusCode.NotFound (each row; the refused rows should be Forbidden but were NotFound); `TicketDeskTicketActivityApiTests.A_ticket_or_an_activity_that_does_not_exist_is_not_found` assertion failed: await post.Content.ReadAsStringAsync() should contain ""title":"No ticket 999999."" but was actually ""
- **Item gate**: Verification green: roadmap item gate (integration tests: TicketWorkflowParityTests, TicketDeskTicketActivityApiTests, TicketDeskTicketActivityPageTests, TicketDeskTicketActivityClientTests, TicketDeskCommentEditorTests).
- **Mutation**: mutation: score 98.3% (killed 119, survived 2, no coverage 0, timeout 0)

The run, 2026-12-12, from the item's base `2ee3d70`. The reference gate needed two runs to be green on the original (13 of 13): the first showed five faults of the tests, not of the original: the priority list's empty choice reads `-- select --`, the owner of a ticket in More Info also gets Force Close, and summernote's own link dialog holds a checkbox, so the status box's selector names the box inside `label.checkbox-inline`. On the port, before its code, all 13 parity tests were red on the missing form.

The twins were seen red before the code on stubs (the contracts, a `TicketWorkflow` that allows nothing, a service delegate answering "Not ported yet."), but for these, red otherwise and so not listed under Tests: the bUnit page tests of `TicketDeskTicketActivityPageTests` (the form's opening, the required comment and Cancel, Assign's values, the status box) were red with `Bunit.MissingEventHandlerException` (the buttons had no handler yet), not on an assertion; `TicketWorkflowTests.The_event_records_the_user_the_time_the_comment_and_the_description` and the unchanged-priority rows of `A_changed_priority_is_set_and_described` were red with `Sequence contains no elements` (no event written); `TicketWorkflowTests.An_activity_the_ticket_or_the_role_does_not_allow_changes_nothing` and `Take_over_keeps_the_same_priority_out_of_the_event` passed on the stub, which allows nothing (the first pins the refusal; the mutation check shows both can fail).

After the code: two test-setup faults, not assertions, were repaired: the API tests' fake clock stands before the seeded events, so the twins advance it before their posts; and the comment editor needed a synchronous `Dispose` for bUnit's container. One row of the BR-12 table was wrong in the test (an administrator acting as the owner may resolve a ticket whose owner is also its assignee): it was corrected to the original's rule, and a refused administrator row on an unassigned ticket added. The first mutation check (90.9%) was red on six mutants without coverage in the client; four tests were written after the code, so not seen red (T-2; the mutation check shows they can fail): `TicketDeskTicketActivityPageTests.Another_activity_replaces_the_open_form_and_another_ticket_closes_it`, `A_refused_activity_keeps_the_form`, `An_assignment_without_users_or_priority_sends_none` and `TicketDeskCommentEditorTests.The_editor_is_read_only_once_started_and_stops_nothing_once_released`. The item gate ran again (77 of 77; Unit 284), then the mutation check (above); its two survivors are classified in `_port/items/P-012/mutation-P-012.md`, both accepted.

The first feature gate was red on three tests of `SignInParityTests` (the administrator's settings menu and two rows of the lockout), which P-012 does not touch: alone they were green (45 of 45), and so was the whole Parity folder in one run (235 of 235); the format check then asked for the controller's imports in order. The feature gate ran again: green (Unit 284, Architecture 20, Integration 622, format). The mutation check did not run again: only the order of the imports changed.

What the port does not carry over, none of which a user sees: Edit and Edit Attachments keep their buttons; their forms are P-013's and P-015's, and the API answers 404 for them until then. The event notifications of each activity are P-014's. The original enforces the required comment only in its form (`TicketActionManager.cs:25`, its own TODO), and so does the port: the API accepts an activity without a comment, as the original's action does.

## Review

- **Verdict**: <PARITY, DIFFERENCES (n) or NOT WALKED>, <YYYY-MM-DD>, <report path>

## Questions

A bare `Q-3` is this note's own question or the roadmap's; a question of another artefact is named with that artefact before its id, `inventory Q-12` or `reference run Q-5`, never put in backticks.

None.

## Cost

- **Start**: 2026-12-12 15:22
- **End**: 2026-12-12 16:20
- **Elapsed**: 0h 58m
- **Agent cost**: pending
- **Owner time**: pending

## Lessons for the pack

- An item whose original keeps a form's state in another name than its action reads (Re-open's box posts as `reactivate`, its action reads `assignToMe`) is ported as the action behaves, not as the form's label says; a parity test that checks the box pins it.
- A parity test that changes tickets keeps a copy of the rows it changes (a `SELECT … INTO` table) and puts them back in its dispose, with the same SQL on both, or the ticket center's later counts and orders break in the full run.
- A bUnit twin of a page's button is red on `MissingEventHandlerException` while the button has no handler; a stub handler that does nothing makes it red on its assertion instead, as the porting rule asks of a twin.
- The API tests' fake clock stands at a fixed date before the demo data's events; a twin that orders events by date advances it first.
