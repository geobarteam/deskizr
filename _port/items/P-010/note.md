# Port note: P-010 View a ticket: details, event history, attachment list, the activity buttons the user may use, subscribe or unsubscribe; HTML sanitized, Markdown rendered; pending users refused other users' tickets

## Item

- **Id**: P-010
- **Name**: View a ticket: details, event history, attachment list, the activity buttons the user may use, subscribe or unsubscribe; HTML sanitized, Markdown rendered; pending users refused other users' tickets
- **Class**: Port

## Source paths

Here and in Target paths a code span that looks like a path (it holds a / or ends in a file extension, such as Web.config, with its lines if any) is checked as one: it exists, and so do its lines; any other code span is not read as a path.

`TicketDesk/TicketDesk.Web.Client/Controllers/TicketController.cs:42-60` (the ticket, or the ticket center), `TicketDesk/TicketDesk.Web.Client/Controllers/TicketController.cs:118-169` (the three child actions and the subscription), `TicketDesk/TicketDesk.Web.Client/Views/Ticket/Index.cshtml`, `TicketDesk/TicketDesk.Web.Client/Views/Ticket/_TicketDetails.cshtml`, `TicketDesk/TicketDesk.Web.Client/Views/Ticket/_TicketEvents.cshtml`, `TicketDesk/TicketDesk.Web.Client/Views/Ticket/_TicketFiles.cshtml`, `TicketDesk/TicketDesk.Web.Client/Controllers/TicketActivityController.cs` (`ActivityButtons`), `TicketDesk/TicketDesk.Web.Client/Views/TicketActivity/_ActivityButtons.cshtml`, `TicketDesk/TicketDesk.Domain/Infrastructure/TdDomainSecurityProviderBase.cs:63-119`, `TicketDesk/TicketDesk.Domain/Model/Ticket.cs:311-393`, `TicketDesk/TicketDesk.Domain/Model/TicketActivity.cs`, `TicketDesk/TicketDesk.Web.Client/Scripts/ticketdesk/edit-ticket.js:162-174`, `TicketDesk/TicketDesk.Web.Client/Scripts/ticketdesk/edit-ticket.js:243-251`, `TicketDesk/TicketDesk.Web.Client/Scripts/ticketdesk/locale_en-US.js`, `TicketDesk/TicketDesk.Web.Client/Models/Extensions/TicketExtensions.cs:80-90`, `TicketDesk/TicketDesk.Web.Client/Models/Extensions/TicketEventExtensions.cs:31-38`, `TicketDesk/TicketDesk.Web.Client/Models/Extensions/StringExtensions.cs`, `TicketDesk/TicketDesk.IO/FileStorage/TicketDeskFileStorage.cs:81-95`, `TicketDesk/TicketDesk.IO/FileStorage/TicketDeskFileStorage.cs:138-142`

The original as it runs: the reference run's Reset with demo data and its Start, the ticket page read in a browser signed in as the demo users on 2026-12-12 through the parity tests (13 of 13 green on the original).

## Target paths

API: `src/Host/TicketDesk/Api/Controllers/TicketController.cs` (`GET /api/ticket/{id}`, `POST /api/ticket/{id}/change-subscription`, the ticket users), `src/Host/TicketDesk/Api/Program.cs` (the file store's folder, `TicketDesk:FileStorePath`)

Application: `src/Application/Tickets/Queries/GetTicket/GetTicketQuery.cs`, `src/Application/Tickets/Handlers/ChangeTicketSubscription/ChangeTicketSubscriptionHandler.cs`, `src/Application/Tickets/Domain/` (TicketsDomain.cs until it was split one type per file, 2026-12-17) (`TicketActivity`, `TicketActivities`, `TicketSubscriber`, `ITicketSubscriberRepository`, `ITicketTextGateway`, `IAttachmentStoreGateway`, `FileStoreSetting`), `src/Application/Tickets/Infrastructure/` (TicketsInfrastructure.cs until it was split one type per file, 2026-12-17) (`TicketSubscriberMapping`, `TicketSubscriberRepository`, `TicketTextGateway` on Markdig and HtmlSanitizer, `AttachmentStoreGateway`), `src/Application/Deskizr.Application.csproj`, `Directory.Packages.props` (Markdig 1.6.0, HtmlSanitizer 11.0.88)

Contracts: `src/Contracts/Tickets/` (TicketsContracts.cs until it was split one type per file, 2026-12-17) (`GetTicket`, `TicketDto`, `TicketActivityDto`, `TicketEventDto`, `ChangeTicketSubscription`, `TicketSubscriptionDto`, the Refit interface `ITicketApi`)

Client: `src/Host/TicketDesk/Client/Tickets/Pages/TicketPage.razor`, `src/Host/TicketDesk/Client/Tickets/TicketViewModel.cs`, `src/Host/TicketDesk/Client/Tickets/TicketServiceDelegate.cs`, `src/Host/TicketDesk/Client/ClientRegistration.cs`

Run script: `_tools/port.mjs` (the API's file store in the folder filestore of its run state, artifacts/port-run, emptied by reset)

Tests: `src/Test/Integration/Parity/TicketViewParityTests.cs`, `src/Test/Integration/Parity/ParitySelectors.cs`, `src/Test/Integration/Parity/ParityFixture.cs` (`AttachmentFolder`), `src/Test/Integration/Tickets/TicketDeskTicketApiTests.cs`, `src/Test/Integration/Tickets/TicketDeskTicketPageTests.cs` (with `TicketDeskTicketClientTests`), `src/Test/Unit/Tickets/TicketActivitiesTests.cs`; the mutation evidence `_port/items/P-010/mutation-P-010.md`

## Behaviour

Each observable behaviour of the source, with the parity test that pins it.

| Behaviour | Source | Parity test |
|---|---|---|
| The details panel: the status, the number and the title; the project; the tags; the priority, category and type; the assigned user (the label Unassigned when none), the owner; the details as sanitized HTML; the side panel's dates, users, durations and subscribers | `TicketDesk/TicketDesk.Web.Client/Views/Ticket/_TicketDetails.cshtml`, `TicketDesk/TicketDesk.Web.Client/Controllers/TicketController.cs:135-143` | `TicketViewParityTests.The_ticket_shows_its_details_its_activity_buttons_its_history_and_the_way_back` |
| The activity buttons: what the ticket's state allows the user, within the role's permissions, in the order of the flags; an administrator also gets what the owner may do | `TicketDesk/TicketDesk.Domain/Infrastructure/TdDomainSecurityProviderBase.cs:63-119`, `TicketDesk/TicketDesk.Domain/Model/Ticket.cs:311-393` | `TicketViewParityTests.The_activity_buttons_are_the_ones_the_ticket_and_the_role_allow` |
| The event history, newest first: who, what and when, and the comment as sanitized HTML when it has one | `TicketDesk/TicketDesk.Web.Client/Views/Ticket/_TicketEvents.cshtml` | `TicketViewParityTests.The_ticket_shows_its_details_its_activity_buttons_its_history_and_the_way_back`, `TicketViewParityTests.Markdown_is_rendered_and_html_is_sanitized_in_the_details_and_the_comments` |
| Markdown rendered with automatic links and a line break per new line; scripts and event handler attributes removed from the details and the comments (DEV-11) | `TicketDesk/TicketDesk.Web.Client/Models/Extensions/StringExtensions.cs`, `TicketDesk/TicketDesk.Web.Client/Models/Extensions/TicketExtensions.cs:80-90`, `TicketDesk/TicketDesk.Web.Client/Models/Extensions/TicketEventExtensions.cs:31-38` | `TicketViewParityTests.Markdown_is_rendered_and_html_is_sanitized_in_the_details_and_the_comments` |
| The files attached to the ticket, by name, under the heading Files:; no panel without files | `TicketDesk/TicketDesk.Web.Client/Views/Ticket/_TicketFiles.cshtml`, `TicketDesk/TicketDesk.IO/FileStorage/TicketDeskFileStorage.cs:81-95` | `TicketViewParityTests.The_files_attached_to_the_ticket_are_listed` |
| The watch button: Watch with the title Watch Ticket; a click subscribes the user, the button reads Unwatch and the user is among the subscribers; a click again ends it | `TicketDesk/TicketDesk.Web.Client/Controllers/TicketController.cs:145-169`, `TicketDesk/TicketDesk.Web.Client/Scripts/ticketdesk/edit-ticket.js:162-174` | `TicketViewParityTests.Watch_subscribes_the_user_to_the_ticket_and_unwatch_ends_it` |
| Any ticket user opens any ticket; a pending user goes to access denied | `TicketDesk/TicketDesk.Web.Client/Controllers/TicketController.cs:33` | `TicketViewParityTests.A_ticket_user_opens_any_ticket_and_a_pending_user_none` |
| A ticket that does not exist, or no ticket, goes to the ticket center | `TicketDesk/TicketDesk.Web.Client/Controllers/TicketController.cs:42-55` | `TicketViewParityTests.A_ticket_that_does_not_exist_or_no_ticket_goes_to_the_ticket_center` |
| Back to List goes to the ticket center | `TicketDesk/TicketDesk.Web.Client/Views/Ticket/Index.cshtml` | `TicketViewParityTests.The_ticket_shows_its_details_its_activity_buttons_its_history_and_the_way_back` |

## Tests

Every test of the item: each parity test, its in-process twin, and the behaviour both pin, with its DEV-n when it carries one (the DEV listed under Deviations). The Seen red line names each of them.

| Parity test | In-process twin | Behaviour |
|---|---|---|
| `TicketViewParityTests.The_ticket_shows_its_details_its_activity_buttons_its_history_and_the_way_back` | `TicketDeskTicketApiTests.The_ticket_answers_its_details_names_activities_and_history` | The ticket's data, names, activities and history from the API |
| `TicketViewParityTests.The_ticket_shows_its_details_its_activity_buttons_its_history_and_the_way_back` | `TicketDeskTicketPageTests.The_page_shows_the_details_the_activity_buttons_the_history_and_the_way_back` | The page's panels, labels, dates and the way back |
| `TicketViewParityTests.The_ticket_shows_its_details_its_activity_buttons_its_history_and_the_way_back` | `TicketDeskTicketPageTests.A_ticket_without_a_due_date_an_assigned_user_or_a_priority_shows_none` | Empty values, the assigned user named, the file list |
| `TicketViewParityTests.The_ticket_shows_its_details_its_activity_buttons_its_history_and_the_way_back` | `TicketDeskTicketClientTests.The_ticket_calls_take_their_routes_and_read_the_answers` | The client's routes and JSON |
| `TicketViewParityTests.The_activity_buttons_are_the_ones_the_ticket_and_the_role_allow` | `TicketActivitiesTests.The_activities_are_what_the_ticket_allows_the_user_within_the_role` | The activity rule, every branch |
| `TicketViewParityTests.The_activity_buttons_are_the_ones_the_ticket_and_the_role_allow` | `TicketDeskTicketApiTests.An_administrator_gets_the_activities_of_the_owner_too` | An administrator acts as the owner too |
| `TicketViewParityTests.Markdown_is_rendered_and_html_is_sanitized_in_the_details_and_the_comments` | `TicketDeskTicketApiTests.Markdown_is_rendered_and_html_is_sanitized` | Markdown rendered, HTML sanitized (DEV-11) |
| `TicketViewParityTests.The_files_attached_to_the_ticket_are_listed` | `TicketDeskTicketApiTests.The_files_of_the_ticket_are_listed_by_name` | The file store's files by name |
| `TicketViewParityTests.Watch_subscribes_the_user_to_the_ticket_and_unwatch_ends_it` | `TicketDeskTicketApiTests.Watch_subscribes_the_user_and_again_ends_it` | The subscription kept and ended |
| `TicketViewParityTests.Watch_subscribes_the_user_to_the_ticket_and_unwatch_ends_it` | `TicketDeskTicketPageTests.The_watch_button_changes_the_subscription_and_shows_the_ticket_again` | The button's text, title and icon, the ticket shown again |
| `TicketViewParityTests.A_ticket_user_opens_any_ticket_and_a_pending_user_none` | `TicketDeskTicketApiTests.Each_role_reads_and_watches_a_ticket_as_its_role_allows` | Every role against both actions (BR-12) |
| `TicketViewParityTests.A_ticket_that_does_not_exist_or_no_ticket_goes_to_the_ticket_center` | `TicketDeskTicketApiTests.A_ticket_that_does_not_exist_is_not_found` | 404 with its problem details on both routes |
| `TicketViewParityTests.A_ticket_that_does_not_exist_or_no_ticket_goes_to_the_ticket_center` | `TicketDeskTicketPageTests.A_ticket_that_does_not_exist_goes_to_the_ticket_center` | A missing ticket goes to the ticket center |
| `TicketViewParityTests.A_ticket_that_does_not_exist_or_no_ticket_goes_to_the_ticket_center` | `TicketDeskTicketPageTests.No_ticket_goes_to_the_ticket_center` | No ticket goes to the ticket center |
| `TicketViewParityTests.A_ticket_that_does_not_exist_or_no_ticket_goes_to_the_ticket_center` | `TicketDeskTicketPageTests.A_failure_of_the_api_shows_the_error_page` | Any other failure shows the error page |

## Flows

Both applications started on their demo data in their first state: the original by `node _port/reference/reset.mjs --demo` and `node _port/reference/start.mjs`; the port by the Project settings' Human check in demo mode (`node _tools/port.mjs reset`, `node _tools/port.mjs start --demo`). Each flow signs in with the demo password 123456. The demo data: 37 tickets in Default, each tagged test and moretest, no subscriber, no attached file.

| # | Flow | Outcome |
|---|---|---|
| W-1 | Sign in as `staff@example.com`, open Ticket Center, Open Tickets, click the row of Test Ticket A | The ticket's page: Active, its number, Test Ticket A; Default; the tags test and moretest; Low Priority Software Problem, Assigned To: Admin User, Owned By: Regular User; the Lorem ipsum details; the side panel with HelpDesk User as Updated By and Status By, Regular User as Created By, no subscriber; the buttons Comment, Take Over, Re-assign, Edit Attachments; no Files panel; the Activity panel with Regular User created the ticket and its date |
| W-2 | On Test Ticket A, click Watch; reload the page; click Unwatch | The button reads Unwatch (title Unwatch Ticket) and HelpDesk User is listed under Subscribers, still after the reload; after Unwatch the button reads Watch and no subscriber is listed |
| W-3 | Click Back to List | The ticket center |
| W-4 | Sign in as `user@example.com`, open the ticket Test Unassigned Ticket, then Test Ticket L | Test Unassigned Ticket: Assigned To: the warning label Unassigned; the buttons Comment, Force Close, Edit Attachments, Edit. Test Ticket L (Closed): the button Re-open only |
| W-5 | Sign in as `admin@example.com`, open Test Ticket B | The buttons Comment, Request More Info, Resolve, Pass, Give Up, Force Close, Edit Attachments, Edit |
| W-6 | Signed in as `staff@example.com`, enter the address `ticket/999999`, then `ticket` | Both show the ticket center |

## Deviations

DEV-11 (approved): Markdown is rendered with Markdig, configured to MarkdownSharp's options (automatic links, a line break per new line), in place of MarkdownSharp; HtmlSanitizer stays, at its current version. The parity tests compare the rendered elements (bold, the line break, the link, no script, no event handler) the same on both. DEV-27 (approved, port-wide): the page and its partials become one client page fed by `GET /api/ticket/{id}`; the watch button is a JSON request. DEV-30 (approved by the owner 2026-12-12): the user names of the details' lines are HTML-encoded, where the original inserts them as raw HTML. DEV-7 does not name P-010; the watch button is a JSON request under DEV-27, as every state change of the port is.

## Proof

- **Reference gate**: Verification green: reference gate (against the original; tests: TicketViewParityTests, DatabaseParityTests, TicketCenterParityTests).
- **Seen red on the port**: `TicketViewParityTests.The_ticket_shows_its_details_its_activity_buttons_its_history_and_the_way_back` red because the page is missing: Expect(locator).ToHaveTextAsync(expected) failed Locator("#ticketDetailPanel > .panel-heading .panel-title") Error: element(s) not found, the port showing its Not Found page; `TicketViewParityTests.The_activity_buttons_are_the_ones_the_ticket_and_the_role_allow` red because the page is missing: Expect(locator).ToHaveTextAsync(expected) failed Locator("#ticketDetailPanel > .panel-heading .panel-title").Nth(2) Expected: "Test Ticket L" Error: element(s) not found; `TicketViewParityTests.Markdown_is_rendered_and_html_is_sanitized_in_the_details_and_the_comments` red because the page is missing: Expect(locator).ToHaveTextAsync(expected) failed Locator("#detailsText strong") Expected: "bold" Error: element(s) not found; `TicketViewParityTests.The_files_attached_to_the_ticket_are_listed` red because the page is missing: Locator("#attachmentsPanel .panel-heading") Expected: "Files:" Error: element(s) not found; `TicketViewParityTests.Watch_subscribes_the_user_to_the_ticket_and_unwatch_ends_it` red because the page is missing: Expect(locator).ToHaveTextAsync(expected) failed Locator("#watch") Expected: "Watch" Error: element(s) not found; `TicketViewParityTests.A_ticket_user_opens_any_ticket_and_a_pending_user_none` red because the page is missing: Expect(locator).ToHaveCountAsync(expected) failed Locator("#ticketDetailPanel > .panel-heading .panel-title") Expected: 3 Received: 0; `TicketViewParityTests.A_ticket_that_does_not_exist_or_no_ticket_goes_to_the_ticket_center` red because the route is missing: Expect(page).ToHaveURLAsync(expected) failed Expected: "https://localhost:7070/tickets" Received: "https://localhost:7070/ticket"; `TicketDeskTicketApiTests.The_ticket_answers_its_details_names_activities_and_history` assertion failed: response.StatusCode should be HttpStatusCode.OK but was HttpStatusCode.NotFound; `TicketDeskTicketPageTests.The_page_shows_the_details_the_activity_buttons_the_history_and_the_way_back` assertion failed: The assertion did not pass within the timeout period, Texts(cut, "#ticketDetailPanel > .panel-heading .panel-title") should be ["More Info", "#4", "Fourth ticket"] but was []; `TicketDeskTicketPageTests.A_ticket_without_a_due_date_an_assigned_user_or_a_priority_shows_none` assertion failed: The assertion did not pass within the timeout period, the page showed no details line; `TicketDeskTicketClientTests.The_ticket_calls_take_their_routes_and_read_the_answers` assertion failed: ticket.Error should be null but was "Not ported yet."; `TicketActivitiesTests.The_activities_are_what_the_ticket_allows_the_user_within_the_role` assertion failed: string.Join(", ", activities) should be "AddComment, TakeOver, Assign, ModifyAttachments" but was ""; `TicketDeskTicketApiTests.An_administrator_gets_the_activities_of_the_owner_too` assertion failed: response.StatusCode should be HttpStatusCode.OK but was HttpStatusCode.NotFound; `TicketDeskTicketApiTests.Markdown_is_rendered_and_html_is_sanitized` assertion failed: response.StatusCode should be HttpStatusCode.OK but was HttpStatusCode.NotFound; `TicketDeskTicketApiTests.The_files_of_the_ticket_are_listed_by_name` assertion failed: response.StatusCode should be HttpStatusCode.OK but was HttpStatusCode.NotFound; `TicketDeskTicketApiTests.Watch_subscribes_the_user_and_again_ends_it` assertion failed: response.StatusCode should be HttpStatusCode.OK but was HttpStatusCode.NotFound; `TicketDeskTicketPageTests.The_watch_button_changes_the_subscription_and_shows_the_ticket_again` assertion failed: The assertion did not pass within the timeout period, Texts(cut, "#watch") should be ["Unwatch"] but was []; `TicketDeskTicketApiTests.Each_role_reads_and_watches_a_ticket_as_its_role_allows` assertion failed: get.StatusCode should be HttpStatusCode.Forbidden but was HttpStatusCode.NotFound (the pending row; the other rows should be OK but were NotFound); `TicketDeskTicketApiTests.A_ticket_that_does_not_exist_is_not_found` assertion failed: await get.Content.ReadAsStringAsync() should contain ""title":"No ticket 999999."" but was actually ""; `TicketDeskTicketPageTests.A_ticket_that_does_not_exist_goes_to_the_ticket_center` assertion failed: navigation.Uri should be "http://localhost/tickets" but was "http://localhost/"; `TicketDeskTicketPageTests.No_ticket_goes_to_the_ticket_center` assertion failed: navigation.Uri should be "http://localhost/tickets" but was "http://localhost/"; `TicketDeskTicketPageTests.A_failure_of_the_api_shows_the_error_page` assertion failed: Render<TicketPage>(…) should throw System.InvalidOperationException but did not
- **Item gate**: Verification green: roadmap item gate (integration tests: TicketViewParityTests, TicketDeskTicketApiTests, TicketDeskTicketPageTests, TicketDeskTicketClientTests, DatabaseParityTests, TicketCenterParityTests).
- **Mutation**: mutation: score 96% (killed 144, survived 6, no coverage 0, timeout 1)

The run, 2026-12-12, from the item's base `54ab7d0`. The reference gate needed three runs to be green on the original (13 of 13): the first two showed faults of the tests, not of the original: a summary selector that also matched the outer column, the watch button's title, which Bootstrap's tooltip moves into `data-original-title` (the selector map now names the title's attribute per application: `data-original-title` on the original, `title` on the port), and regular expressions that did not allow the markup's white space. On the port, before its code: the parity tests 12 of 13 red, the pending-user row of `A_ticket_user_opens_any_ticket_and_a_pending_user_none` already green through P-004's page rule (its theory red on the internal-user row). With the contracts, a page that renders nothing and a service delegate stub answering "Not ported yet." in place, the twins were red on assertions, but two: `An_anonymous_caller_is_refused_both` passed because the API's fallback policy refuses an anonymous call to any route, the missing ones too, and was removed (R-2; the anonymous refusal is P-004's, pinned there), and `A_ticket_that_does_not_exist_is_not_found` passed on the missing route's 404; it now also asserts the problem details' title, and was seen red on that. The item gate was green on its first run (30 of 30; Unit 222, Architecture 20).

The first mutation check (94.7%) was red on two mutants without coverage and showed a survivor of the activity rule. Three tests were written after the code, so not seen red (T-2; the mutation check shows they can fail): the row "help desk, more info, assigned to another" of `TicketActivitiesTests`, `TicketDeskTicketApiTests.A_subscriber_who_is_no_user_is_listed_without_a_name` and `TicketDeskTicketPageTests.An_owner_who_is_no_user_is_named_by_nothing`. The item gate ran green again (32 of 32; Unit 223), then the mutation check (above); its six survivors are classified in `_port/items/P-010/mutation-P-010.md`: five equivalent, the handler's null guard accepted.

The first feature gate was red on `DatabaseParityTests.The_three_demo_users_exist_in_their_roles` and `TicketCenterParityTests.The_filters_and_the_page_size_change_the_list_and_are_kept`, both green alone: the role users `TicketViewParityTests` adds stayed in the database for the tests after it. Its `DisposeAsync` now removes them, with the same SQL on both, as P-005's and P-006's tests do. The reference gate ran again with those two classes (72 of 72), the item gate again (91 of 91), then the feature gate (Unit 223, Architecture 20, Integration 501, format). The mutation check did not run again: only a test changed.

What the port does not carry over, none of which a user sees: the original renders the user names of the details' lines with `Html.Raw`; the port encodes them (DEV-30, approved by the owner 2026-12-12), and since the original's request validation refuses markup in any display name a user enters, every name it accepts shows the same. The file links point at `/file/{id}/{name}` as the original's; the download itself is P-015's. An activity's button shows; its form comes with the items that port each activity (P-012 and later). Ending a subscription whose user has queued notifications is P-021's (the demo data has none).

## Review

- **Verdict**: PARITY, 2026-12-12, artifacts/P-010-parity-report.md
- **Walk-through**: 6 flows EQUIVALENT, 2026-12-12

## Questions

A bare `Q-3` is this note's own question or the roadmap's; a question of another artefact is named with that artefact before its id, `inventory Q-12` or `reference run Q-5`, never put in backticks.

None.

## Cost

- **Start**: 2026-12-12 05:42
- **End**: 2026-12-12 06:47
- **Elapsed**: 1h 05m
- **Agent cost**: pending
- **Owner time**: pending

## Lessons for the pack

- A Bootstrap tooltip moves an element's `title` into `data-original-title` once it is set up, so a parity test of a title reads the attribute through the selector map, one name per application.
- Playwright's `ToHaveTextAsync` normalizes white space for a string but not for a regular expression: a pattern that must match markup's text allows `\s*` around it.
- A parity test that adds users to the shared database removes them when its class ends: a later item's test that counts the users, or lists them in a filter, is red only in the full run.
- The anonymous refusal of a new API route is the fallback policy's and passes before the route exists; like a missing route's 404, it is pinned once (P-004) and not as an item's twin, or the twin asserts what only the item gives (the problem details' title).
