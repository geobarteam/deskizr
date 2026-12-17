# Port note: P-014 Subscriptions and unread markers: owner, assignee and actors subscribed, a notification row per event and subscriber, the new and unread markers in the lists, the subscription toggle

## Item

- **Id**: P-014
- **Name**: Subscriptions and unread markers: owner, assignee and actors subscribed, a notification row per event and subscriber, the new and unread markers in the lists, the subscription toggle
- **Class**: Port

## Source paths

Here and in Target paths a code span that looks like a path (it holds a / or ends in a file extension, such as Web.config, with its lines if any) is checked as one: it exists, and so do its lines; any other code span is not read as a path.

`TicketDesk/TicketDesk.Domain/TdDomainContext.cs:255-284`, `TicketDesk/TicketDesk.Domain/TdDomainContext.cs:99-106`, `TicketDesk/TicketDesk.Domain/Model/TicketEvent.cs:99-115`, `TicketDesk/TicketDesk.Domain/Model/TicketEventNotification.cs`, `TicketDesk/TicketDesk.Domain/Model/TicketSubscriber.cs`, `TicketDesk/TicketDesk.Domain/Model/Ticket.cs:295-309`, `TicketDesk/TicketDesk.Web.Client/Controllers/TicketController.cs:145-169`

The original as it runs: through the parity tests (3 of 3 green on the original on their first run, 2026-12-13).

What was already ported before this item, and is not changed by it: the subscribers of a new ticket and of a changed one (`Ticket.EnsureSubscribers`, P-011, P-012, P-013), the watch button and its JSON request (P-010, DEV-7), the subscribers listed on the ticket's page (P-010).

What the original shows that its code does not say at first sight, and that the port follows:

- Only a save that adds an event creates notifications, one per subscriber of the ticket at that save; the user who wrote the event gets a row too when subscribed, read and not new; the help desk user who creates a ticket for another user is no subscriber and gets none.
- Unwatching a ticket removes the user's notifications of that ticket with the subscription (the action loads them with the ticket, and the save deletes the subscriber with its dependants), although the table's key to the subscriber has no cascade (`OnModelCreating` of the domain context).
- The demo data's seed adds no subscriber and no notification (the seed's context has no security provider), as P-003 pinned.
- No list or page of the original reads the new and read markers (`IsNew`, `IsRead` appear in no view and no controller); they are read by the notification queue (P-021). The item's "markers in the lists" are therefore the rows and their markers, which the port writes as the original does; nothing is shown.

## Target paths

Application: `src/Application/Tickets/Domain/` (TicketsDomain.cs until it was split one type per file, 2026-12-17) (`TicketEvent.TicketEventNotifications`, `TicketEvent.CreateSubscriberEventNotifications`, `TicketEventNotification`, called from `TicketWorkflow.Record` and `NewTickets.Create`), `src/Application/Tickets/Infrastructure/` (TicketsInfrastructure.cs until it was split one type per file, 2026-12-17) (`TicketEventNotificationMapping`, the events' notifications in `TicketEventMapping`, `TicketSubscriberRepository.FindAsync` tracking the user's notifications)

Tests: `src/Test/Integration/Parity/NotificationParityTests.cs`, `src/Test/Integration/Tickets/TicketDeskTicketApiTests.cs`, `src/Test/Unit/Tickets/TicketWorkflowTests.cs`, `src/Test/Unit/Tickets/NewTicketsTests.cs`; the mutation evidence `_port/items/P-014/mutation-P-014.md`

## Behaviour

Each observable behaviour of the source, with the parity test that pins it.

| Behaviour | Source | Parity test |
|---|---|---|
| An activity's event notifies every subscriber of the ticket (a watcher, the owner, the assignee): new and unread, and read and not new for the user who wrote it | `TicketDesk/TicketDesk.Domain/TdDomainContext.cs:255-284`, `TicketDesk/TicketDesk.Domain/Model/TicketEvent.cs:99-115` | `NotificationParityTests.An_event_notifies_every_subscriber_and_is_read_for_its_writer` |
| A new ticket's create event notifies its owner and its assignee; its creator, when not subscribed, gets none | `TicketDesk/TicketDesk.Domain/TdDomainContext.cs:355-392`, `TicketDesk/TicketDesk.Domain/Model/TicketEvent.cs:99-115` | `NotificationParityTests.A_new_ticket_notifies_its_owner_and_its_assignee` |
| Unwatching a ticket removes the user's notifications with the subscription; the others' stay | `TicketDesk/TicketDesk.Web.Client/Controllers/TicketController.cs:145-169` | `NotificationParityTests.Unwatching_a_ticket_with_a_notification` |

## Tests

Every test of the item: each parity test, its in-process twin, and the behaviour both pin, with its DEV-n when it carries one (the DEV listed under Deviations). The Seen red line names each of them.

| Parity test | In-process twin | Behaviour |
|---|---|---|
| `NotificationParityTests.An_event_notifies_every_subscriber_and_is_read_for_its_writer` | `TicketWorkflowTests.The_event_notifies_every_subscriber_and_is_read_for_its_writer` | An activity's notifications and their markers |
| `NotificationParityTests.A_new_ticket_notifies_its_owner_and_its_assignee` | `NewTicketsTests.The_create_event_notifies_each_subscriber` | The create event's notifications |
| `NotificationParityTests.Unwatching_a_ticket_with_a_notification` | `TicketDeskTicketApiTests.Unwatch_removes_the_users_notifications_with_the_subscription` | Unwatch removes the user's notifications |

## Flows

- **None**: no page of the original shows a notification or its markers (they are read only by the notification queue, P-021), and the watch button a user clicks is P-010's flow, unchanged in what it shows. The parity tests, which drive the pages in a browser and read the rows through the same SQL on both, are this item's end-to-end comparison.

## Deviations

DEV-7 (approved): the watch button's call is a JSON request of the client (P-010). No parity test carries a deviation.

## Proof

- **Reference gate**: Verification green: reference gate (against the original; tests: NotificationParityTests).
- **Seen red on the port**: `NotificationParityTests.An_event_notifies_every_subscriber_and_is_read_for_its_writer` assertion failed: await NotificationsAsync(id) should be ["1 admin@example.com new 0 read 1", "1 staff@example.com new 1 read 0", "1 user@example.com new 1 read 0"] but was []; `TicketWorkflowTests.The_event_notifies_every_subscriber_and_is_read_for_its_writer` assertion failed: ticket.TicketEvents.Single().TicketEventNotifications.Select(n => (n.SubscriberId, n.IsNew, n.IsRead)) should be [(other, True, False), (owner, True, False), (me, False, True)] but was []; `NotificationParityTests.A_new_ticket_notifies_its_owner_and_its_assignee` assertion failed: await NotificationsAsync(id) should be ["1 admin@example.com new 1 read 0", "1 user@example.com new 1 read 0"] but was []; `NewTicketsTests.The_create_event_notifies_each_subscriber` assertion failed: should be "other new|helper new" but was "" (each row its own); `NotificationParityTests.Unwatching_a_ticket_with_a_notification` assertion failed: await NotificationsAsync(id) should be ["1 admin@example.com new 0 read 1", "1 user@example.com new 1 read 0"] but was []; `TicketDeskTicketApiTests.Unwatch_removes_the_users_notifications_with_the_subscription` assertion failed: response.StatusCode should be HttpStatusCode.OK but was HttpStatusCode.InternalServerError
- **Item gate**: Verification green: roadmap item gate (integration tests: NotificationParityTests, TicketDeskTicketApiTests).
- **Mutation**: mutation: score 90.5% (killed 19, survived 2, no coverage 0, timeout 0)

The run, 2026-12-13, from the item's base `60e4dca`. Before the code the port had the notification type and its mapping with a `CreateSubscriberEventNotifications` that adds nothing, so every twin failed on its assertion; the API twin failed on the SQL Server's refusal to delete a subscriber its notifications still name (500). Item gate: Unit 332, Architecture 20, Integration 4. The first feature gate was red on three tests of `TicketDeskTicketApiTests` (Integration 743 of 746): the API twin left notification rows, and the class's per-test setup, which deletes the subscribers, was refused by their key; the setup now deletes the notifications first (a fault of the test's setup, no assertion changed). The item gate ran again over the whole class: green (Unit 332, Architecture 20, Integration 15). The feature gate then ran once: green (Unit 332, Architecture 20, Integration 746, the format check). The two survivors are EF Core mapping lines, accepted as a class (porting BR-33).

## Review

- **Verdict**: PARITY, 2026-12-13, artifacts/P-014-parity-report.md

## Questions

A bare `Q-3` is this note's own question or the roadmap's; a question of another artefact is named with that artefact before its id, `inventory Q-12` or `reference run Q-5`, never put in backticks.

None.

## Cost

- **Start**: 2026-12-13 18:40
- **End**: 2026-12-13 19:21
- **Elapsed**: 0h 41m
- **Agent cost**: pending
- **Owner time**: pending

## Lessons for the pack

- A table the original's schema gives no cascade can still lose its rows with a parent the original's EF6 save deletes, when the action loaded them: read what the action includes before trusting the foreign key's delete rule, and pin it with a parity test.
