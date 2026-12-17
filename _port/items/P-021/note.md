# Port note: P-021 Notification queue

## Item

- **Id**: P-021
- **Name**: Notification queue: notifications created per subscriber after each save (anti-noise rules), consolidated over the delay, queued with their destinations; the new-ticket broadcast
- **Class**: Redesign

## Source paths

Here and in Target paths a code span that looks like a path (it holds a / or ends in a file extension, such as Web.config, with its lines if any) is checked as one: it exists, and so do its lines; any other code span is not read as a path.

`TicketDesk/TicketDesk.Web.Client/App_Start/Startup.PushNotifications.cs`
`TicketDesk/TicketDesk.Web.Client/Models/Extensions/TicketEventNotificationExtensions.cs`
`TicketDesk/TicketDesk.Web.Client/Infrastructure/PushNotifications/InProcessPushNotificationScheduler.cs`
`TicketDesk/TicketDesk.Web.Client/Views/Emails/Ticket.cshtml`
`TicketDesk/TicketDesk.Domain/TdDomainContext.cs:29-62`
`TicketDesk/TicketDesk.Domain/TdDomainContext.cs:225-284`
`TicketDesk/TicketDesk.PushNotifications/TdPushNotificationContext.cs`
`TicketDesk/TicketDesk.PushNotifications/Model/`
`TicketDesk/TicketDesk.PushNotifications/Migrations/DemoPushNotificationDataManager.cs`

## Target paths

`src/Contracts/Tickets/` (NotificationQueueContracts.cs until it was split one type per file, 2026-12-17)
`src/Contracts/Users/` (NotificationSubscriberContracts.cs until it was split one type per file, 2026-12-17)
`src/Application/ApplicationRegistration.cs`
`src/Application/Tickets/Domain/` (NotificationQueueDomain.cs until it was split one type per file, 2026-12-17)
`src/Application/Tickets/Handlers/QueueTicketNotifications/QueueTicketNotificationsHandler.cs`
`src/Application/Tickets/Handlers/EnsurePushNotificationSettings/EnsurePushNotificationSettingsHandler.cs`
`src/Application/Tickets/Handlers/CreateTicket/CreateTicketHandler.cs`
`src/Application/Tickets/Handlers/PerformTicketActivity/PerformTicketActivityHandler.cs`
`src/Application/Tickets/Infrastructure/` (NotificationQueueInfrastructure.cs until it was split one type per file, 2026-12-17)
`src/Application/Users/Domain/` (UsersDomain.cs until it was split one type per file, 2026-12-17)
`src/Application/Users/Infrastructure/` (UsersInfrastructure.cs until it was split one type per file, 2026-12-17)
`src/Application/Users/Handlers/EnsureBroadcastDestinations/EnsureBroadcastDestinationsHandler.cs`
`src/Application/Users/Queries/GetNotificationSubscriber/GetNotificationSubscriberQuery.cs`
`src/Host/TicketDesk/Api/Hosting/NotificationQueueService.cs`
`src/Host/TicketDesk/Api/Program.cs`
`src/Test/Integration/Parity/ParityFixture.cs`
`src/Test/Integration/Parity/NotificationQueueParityTests.cs`
`src/Test/Integration/Tickets/TicketDeskNotificationQueueApiTests.cs`

## Behaviour

| Behaviour | Source | Parity test |
|---|---|---|
| Out of demo mode, with notifications on in the push notification settings, each save's new event notifications are queued in the background: per notification, per destination of its subscriber, an item of the ticket scheduled after the initial consolidation delay with the event; disabled with no send date when the subscriber's notifications are off; none for the writer of the event, whose own event anti-noise cancels and whose cancelled new item is not added | `TicketDesk/TicketDesk.Web.Client/App_Start/Startup.PushNotifications.cs:216-257`, `TicketDesk/TicketDesk.PushNotifications/TdPushNotificationContext.cs:112-157`, `TicketDesk/TicketDesk.PushNotifications/Model/TicketPushNotificationEventInfo.cs:33-73`, `TicketDesk/TicketDesk.Web.Client/Models/Extensions/TicketEventNotificationExtensions.cs:58-73` | `NotificationQueueParityTests.A_comment_queues_an_item_per_destination_of_the_other_subscribers` |
| Consolidation: a later event joins the subscriber's item still scheduled for the ticket and moves its send date by the consolidation delay (within the maximum); a disabled item is not consolidated; the subscriber's own event is moved to the item's cancelled events, the item staying scheduled while an event is left | `TicketDesk/TicketDesk.PushNotifications/Model/TicketPushNotificationItem.cs:60-83`, `TicketDesk/TicketDesk.PushNotifications/Model/PushNotificationItem.cs:59-82` | `NotificationQueueParityTests.Events_consolidate_into_the_scheduled_item_and_a_subscriber_s_own_event_is_cancelled_in_it` |
| The new ticket broadcast: for each notification of a new ticket's create event, an item to each destination of the broadcast, sent at once; at start the broadcast's destinations are the help desk users and the administrators (or the custom address of the settings), and on or off as the settings say | `TicketDesk/TicketDesk.Web.Client/App_Start/Startup.PushNotifications.cs:98-214`, `TicketDesk/TicketDesk.PushNotifications/Model/NewTicketPushNotificationInfo.cs:16-39` | `NotificationQueueParityTests.A_new_ticket_is_broadcast_to_the_staff_once_per_notification_of_its_create_event` |
| The queued mail names the ticket by number and title, marked new in the broadcast; stored as JSON in place of the original's serialized mail (DEV-14) | `TicketDesk/TicketDesk.Web.Client/Models/Extensions/TicketEventNotificationExtensions.cs:75-92`, `TicketDesk/TicketDesk.Web.Client/Views/Emails/Ticket.cshtml:18` | `NotificationQueueParityTests.The_queued_mail_names_the_ticket_and_marks_the_broadcast_new_DEV_14` |
| At start the settings are stored with their defaults when none are; in demo mode, or with notifications off, nothing is queued | `TicketDesk/TicketDesk.Web.Client/App_Start/Startup.PushNotifications.cs:38-96`, `TicketDesk/TicketDesk.PushNotifications/TdPushNotificationContext.cs:69-89` | the fixture of `NotificationQueueParityTests` (the original makes its schema and default settings at the first start, then starts with the settings on), and every other parity group, in demo mode, which queues nothing |
| A failure of the background work is logged and the work goes on (DEV-15); the original swallows it | `TicketDesk/TicketDesk.Web.Client/App_Start/Startup.PushNotifications.cs:209-212`, `TicketDesk/TicketDesk.Web.Client/App_Start/Startup.PushNotifications.cs:253-256` | none: no failure can be caused from outside on both; the port's logging is read in its code (`NotificationQueueService`) |

The mail's bodies (HTML and text), its rendering and its delivery are roadmap item P-022's: the queued JSON carries the subject, the ticket, the new-ticket mark and whether there are several projects, what P-022's rendering needs. The broadcast's destinations follow the help desk users and administrators only at start, as in the original. The queue runs in the culture of the request that saved, as the original's background work runs in the request's culture.

## Tests

| Parity test | In-process twin | Behaviour |
|---|---|---|
| `NotificationQueueParityTests.A_comment_queues_an_item_per_destination_of_the_other_subscribers` | `TicketDeskNotificationQueueApiTests.Comments_queue_consolidate_and_cancel_the_writer_s_own_event` | An event's items per destination of the other subscribers |
| `NotificationQueueParityTests.Events_consolidate_into_the_scheduled_item_and_a_subscriber_s_own_event_is_cancelled_in_it` | `TicketDeskNotificationQueueApiTests.Comments_queue_consolidate_and_cancel_the_writer_s_own_event` | Consolidation and the cancelled own event |
| `NotificationQueueParityTests.A_new_ticket_is_broadcast_to_the_staff_once_per_notification_of_its_create_event` | `TicketDeskNotificationQueueApiTests.A_new_ticket_is_broadcast_once_per_notification_of_its_create_event_and_its_mail_names_it` | The new ticket broadcast |
| `NotificationQueueParityTests.The_queued_mail_names_the_ticket_and_marks_the_broadcast_new_DEV_14` | `TicketDeskNotificationQueueApiTests.A_new_ticket_is_broadcast_once_per_notification_of_its_create_event_and_its_mail_names_it` | The queued mail's subject, DEV-14 |

Written after the code, for the mutation check's survivors and uncovered lines (the first run gave 51.1%, the second 82.3% with one mutant without coverage, the third 78.5%), and not seen red (T-2); the mutation runs are their proof: `NotificationQueueTests` (the settings' JSON with the original's defaults, the new event item's variants, the broadcast item on and off, the later event joining an item with the consolidation cut by the minutes part of the time waited, an item without a send date, the queued JSON), `BroadcastDestinationsTests` (the custom address, the staff kept by address and name, other kinds left), `TicketDeskNotificationQueueServiceTests` (DEV-15: a failure logged with its text and the next save queued; nothing queued when off, in demo mode or after a failed start), `TicketDeskNotificationSettingsApiTests` (the default settings stored at start and nothing queued while off; nothing queued in demo mode; a subscriber without settings gets nothing; without anti-noise the writer is notified at once and another ticket's scheduled item is left). The API twin's subject check became an exact check of the queued JSON in the same step. Two aimed tests, added on 2026-12-15 for the two survivors once accepted for the owner, each with its expected value from the original's code: `QueueTicketNotificationsHandlerTests` (the queued mail's more-than-one-project flag off with one project and on with two, `Startup.PushNotifications.cs:190`; kills `QueueTicketNotificationsHandler.cs:37`) and `TicketDeskNotificationSettingsApiTests.A_help_desk_user_with_a_second_role_stays_a_destination_of_the_new_ticket_broadcast` (a role's members include a user with a second role, `TdIdentityExtensions.cs:27`; kills `UsersInfrastructure.cs:89`); both killed their mutant in two runs from the base. Of the 24 survivors of the run that stands, 21 are argument null guards or EF Core mapping lines (accepted as a class, BR-33) and 3 are equivalent; none is left for the owner; see `mutation-P-021.md`. The two runs differ outside the aimed mutants (80.9% with 35 survivors, then 86.9% with 24): some EF Core mapping lines and two mutants classified equivalent are killed in one run and not the other.

## Flows

- **None**: the queue shows in no page of the original: its items stand in the database until roadmap item P-022 delivers them, and the settings that switch it on are P-023's page; the parity tests read the queue through the same SQL on both and are its end-to-end comparison.

## Deviations

DEV-14, DEV-15

## Proof

- **Reference gate**: Verification green: reference gate (against the original; tests: NotificationQueueParityTests).
- **Seen red on the port**: `NotificationQueueParityTests.A_comment_queues_an_item_per_destination_of_the_other_subscribers` assertion failed: queue should be ["ticket staff@example.com Scheduled events 1 canceled 0 retries 0 after 2", "ticket user@example.com Disabled events 1 canceled 0 retries 0 after none"] but was []; `NotificationQueueParityTests.Events_consolidate_into_the_scheduled_item_and_a_subscriber_s_own_event_is_cancelled_in_it` assertion failed: queue should be ["ticket staff@example.com Scheduled events 1 canceled 0 retries 0 after 2", "ticket user@example.com Disabled events 1 canceled 0 retries 0 after none"] but was []; `NotificationQueueParityTests.A_new_ticket_is_broadcast_to_the_staff_once_per_notification_of_its_create_event` assertion failed: queue should be [six items] but was []; `NotificationQueueParityTests.The_queued_mail_names_the_ticket_and_marks_the_broadcast_new_DEV_14` assertion failed: queue should be [six items] but was []; `TicketDeskNotificationQueueApiTests.Comments_queue_consolidate_and_cancel_the_writer_s_own_event` assertion failed: queue should be ["ticket staff@example.com Scheduled events 1 canceled 0 retries 0 after 2", "ticket user@example.com Disabled events 1 canceled 0 retries 0 after none"] but was []; `TicketDeskNotificationQueueApiTests.A_new_ticket_is_broadcast_once_per_notification_of_its_create_event_and_its_mail_names_it` assertion failed: queue should be [six items] but was []
- **Item gate**: Verification green: roadmap item gate (integration tests: NotificationQueueParityTests, TicketDeskNotificationQueueApiTests, TicketDeskNotificationSettingsApiTests).
- **Mutation**: mutation: score 86.9% (killed 159, survived 24, no coverage 0, timeout 0)

## Review

- **Verdict**: PARITY, 2026-12-14, artifacts/P-021-parity-report.md

## Questions

| # | Question | Answer |
|---|---|---|
| Q-1 | With the broadcast set to a custom address, the original adds that address as a new destination at every start, and its second start then fails on the unique index of the destinations. The port does the same (its notification queue then logs the failure and stays off, DEV-15). Keep it, or propose a deviation that adds the address only when it is missing? | Recommended: propose the deviation with P-023, where the broadcast setting becomes editable; until then the setting cannot be changed in the port. Open for the owner; nothing waits on it |

## Cost

- **Start**: 2026-12-14 21:33
- **End**: 2026-12-14 23:23
- **Elapsed**: 1h 50m
- **Agent cost**: pending
- **Owner time**: pending

## Lessons for the pack

- The original's notification handlers are registered only at its start, from settings it reads then: a parity test of background work wired at start needs its settings in the database before the start, and an original that creates its schema lazily (EF6's initializer on first use) needs one start and stop first, so the fixture gets a hook between Reset and Start.
- Background work the API runs in a hosted service is scored unevenly by Stryker.NET (three runs on growing tests gave 51.1%, 82.3% and 78.5%, the EF mapping strings killed in one and surviving in the next): give each rule of such work a unit test, and its host a test with the handlers faked, rather than relying on the API test that drives the save.
- The original's in-process scheduler runs once at start and then every interval: set a long interval in the test settings so that delivery does not race the reading of the queue.
