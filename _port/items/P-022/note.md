# Port note: P-022 E-mail rendering and delivery

## Item

- **Id**: P-022
- **Name**: E-mail rendering and delivery: the ticket e-mail (HTML and text) rendered, delivered through SMTP or SendGrid (the delivery provider the settings name) on the delivery interval with retries; a local SMTP sink as the stand-in on both (reference run Q-5), and a stand-in for the SendGrid API
- **Class**: Replace

## Source paths

Here and in Target paths a code span that looks like a path (it holds a / or ends in a file extension, such as Web.config, with its lines if any) is checked as one: it exists, and so do its lines; any other code span is not read as a path.

`TicketDesk/TicketDesk.Web.Client/Infrastructure/PushNotifications/InProcessPushNotificationScheduler.cs`
`TicketDesk/TicketDesk.Web.Client/App_Start/Startup.PushNotifications.cs`
`TicketDesk/TicketDesk.Web.Client/Models/TicketEmail.cs`
`TicketDesk/TicketDesk.Web.Client/Models/Extensions/TicketEventNotificationExtensions.cs`
`TicketDesk/TicketDesk.Web.Client/Models/Extensions/ClientSettingExtensions.cs`
`TicketDesk/TicketDesk.Web.Client/Views/Emails/Ticket.cshtml`
`TicketDesk/TicketDesk.Web.Client/Views/Emails/Ticket.Html.cshtml`
`TicketDesk/TicketDesk.Web.Client/Views/Emails/Ticket.Text.cshtml`
`TicketDesk/TicketDesk.PushNotifications/PushNotificationDeliveryManager.cs`
`TicketDesk/TicketDesk.PushNotifications/Delivery/`
`TicketDesk/TicketDesk.PushNotifications/Model/ApplicationPushNotificationSetting.cs`
`TicketDesk/TicketDesk.PushNotifications/Model/PushNotificationItem.cs`

## Target paths

`src/Application/Tickets/Domain/` (NotificationDeliveryDomain.cs until it was split one type per file, 2026-12-17)
`src/Application/Tickets/Domain/` (NotificationQueueDomain.cs until it was split one type per file, 2026-12-17)
`src/Application/Tickets/Domain/` (TicketsDomain.cs until it was split one type per file, 2026-12-17)
`src/Application/Tickets/Handlers/DeliverNotifications/DeliverNotificationsHandler.cs`
`src/Application/Tickets/Handlers/QueueTicketNotifications/QueueTicketNotificationsHandler.cs`
`src/Application/Tickets/Infrastructure/` (NotificationDeliveryInfrastructure.cs until it was split one type per file, 2026-12-17)
`src/Application/Tickets/Infrastructure/` (NotificationQueueInfrastructure.cs until it was split one type per file, 2026-12-17)
`src/Application/Tickets/Queries/GetDeliverySchedule/GetDeliveryScheduleQuery.cs`
`src/Application/Users/Queries/GetNotificationDestination/GetNotificationDestinationQuery.cs`
`src/Application/Deskizr.Application.csproj`
`src/Contracts/Tickets/` (NotificationQueueContracts.cs until it was split one type per file, 2026-12-17)
`src/Contracts/Users/` (NotificationSubscriberContracts.cs until it was split one type per file, 2026-12-17)
`src/Host/TicketDesk/Api/Hosting/NotificationDeliveryService.cs`
`src/Host/TicketDesk/Api/Hosting/TicketEmailHtml.razor`
`src/Host/TicketDesk/Api/Hosting/TicketEmailRenderer.cs`
`src/Host/TicketDesk/Api/Program.cs`
`src/Test/Integration/Parity/SmtpSink.cs`
`src/Test/Integration/Parity/NotificationDeliveryParityTests.cs`
`src/Test/Integration/Tickets/TicketDeskNotificationDeliveryApiTests.cs`
`src/Test/Integration/Tickets/TicketDeskNotificationDeliveryRoundApiTests.cs`
`src/Test/Integration/Tickets/TicketEmailRendererTests.cs`
`src/Test/Integration/Tickets/TicketDeskNotificationQueueApiTests.cs`
`src/Test/Unit/Tickets/NotificationDeliveryTests.cs`
`src/Test/Unit/Tickets/QueueTicketNotificationsHandlerTests.cs`

## Behaviour

| Behaviour | Source | Parity test |
|---|---|---|
| Out of demo mode, with notifications on at start, a delivery round runs at start and then every delivery interval; each round sends every item due (scheduled or retrying, its send date passed), earliest first, one after the other, each saved before the next (DEV-17: a hosted service of the API, also on the App Service) | `TicketDesk/TicketDesk.Web.Client/Infrastructure/PushNotifications/InProcessPushNotificationScheduler.cs:24-45`, `TicketDesk/TicketDesk.Web.Client/App_Start/Startup.PushNotifications.cs:57-68`, `TicketDesk/TicketDesk.PushNotifications/PushNotificationDeliveryManager.cs:99-121` | `NotificationDeliveryParityTests.A_new_ticket_s_mail_is_sent_through_smtp_to_each_due_destination` |
| SMTP: the mail to the destination with the subscriber's name, from the configured sender, through the configured server, with a text and an HTML view; sent leaves the item sent with no send date; a disabled item is not sent | `TicketDesk/TicketDesk.PushNotifications/Delivery/SmtpDeliveryProvider.cs:36-68`, `TicketDesk/TicketDesk.PushNotifications/Delivery/Base/PushNotificationDeliveryProviderBase.cs:30-67` | `NotificationDeliveryParityTests.A_new_ticket_s_mail_is_sent_through_smtp_to_each_due_destination` |
| The text body: number, priority, category, type, title, status, assignee, owner, last update (the dates and times in the server's culture, the texts in the request's), details without tags cut at 100 characters, each event with its day and its comment; the project line the view computes is never written (DEV-16) | `TicketDesk/TicketDesk.Web.Client/Views/Emails/Ticket.Text.cshtml:21-59` | `NotificationDeliveryParityTests.The_mail_s_text_body_shows_the_ticket_and_its_activity` |
| The HTML body: status, number and title each a link to the ticket's page under the site root, tags, priority line, project when there are several, assignee (Unassigned as a tag), owner, last update, details, each event with its comment (DEV-16) | `TicketDesk/TicketDesk.Web.Client/Views/Emails/Ticket.Html.cshtml:21-182` | `NotificationDeliveryParityTests.The_mail_s_html_body_links_the_ticket_and_shows_its_activity` |
| The mail is rendered when it is queued, from the ticket as it stands then, and stored with the queued item (DEV-14's JSON now holds the bodies) | `TicketDesk/TicketDesk.Web.Client/Models/Extensions/TicketEventNotificationExtensions.cs:46-92` | the three parity tests (the mail received is the one queued) |
| A failed attempt is retried: the retry counted when the item was already retrying, the send date moved by the retry interval XOR the count, failed with no send date past the retries; a destination without a provider is not available; an SMTP failure ends the round with the item left as it was (the original rethrows); SendGrid answers not sent on any failure, and always with open tracking on | `TicketDesk/TicketDesk.PushNotifications/Delivery/Base/PushNotificationDeliveryProviderBase.cs:30-67`, `TicketDesk/TicketDesk.PushNotifications/PushNotificationDeliveryManager.cs:140-149`, `TicketDesk/TicketDesk.PushNotifications/Delivery/SmtpDeliveryProvider.cs:60-65`, `TicketDesk/TicketDesk.PushNotifications/Delivery/SendGridDeliveryProvider.cs:41-108` | none on both: a failure cannot be caused on the original from outside without breaking its round for the other tests; pinned in process by `NotificationDeliveryTests` and `TicketDeskNotificationDeliveryRoundApiTests` |
| SendGrid: the HTML body only, to the destination with the subscriber's name, from the configured sender, click tracking as configured, sent whatever the API answers | `TicketDesk/TicketDesk.PushNotifications/Delivery/SendGridDeliveryProvider.cs:41-108` | none on both: the original's SendGrid client always calls SendGrid's own API and cannot be pointed at a stand-in (Q-1); pinned in process against a stand-in by `TicketDeskNotificationDeliveryRoundApiTests` |

## Tests

| Parity test | In-process twin | Behaviour |
|---|---|---|
| `NotificationDeliveryParityTests.A_new_ticket_s_mail_is_sent_through_smtp_to_each_due_destination` | `TicketDeskNotificationDeliveryApiTests.A_new_ticket_s_mail_is_rendered_and_sent_through_smtp_at_the_next_round` | The round and the SMTP delivery, DEV-17 |
| `NotificationDeliveryParityTests.The_mail_s_text_body_shows_the_ticket_and_its_activity` | `TicketDeskNotificationDeliveryApiTests.A_new_ticket_s_mail_is_rendered_and_sent_through_smtp_at_the_next_round` | The text body, DEV-16 |
| `NotificationDeliveryParityTests.The_mail_s_html_body_links_the_ticket_and_shows_its_activity` | `TicketDeskNotificationDeliveryApiTests.A_new_ticket_s_mail_is_rendered_and_sent_through_smtp_at_the_next_round` | The HTML body, DEV-16 |

Written after the code, for the rules a parity test cannot reach and for the mutation check, and not seen red (T-2); the mutation runs are their proof: `NotificationDeliveryTests` (the outcome of an attempt with the XOR retry dates, the provider of a destination, the settings' and the providers' defaults, a round sending and saving each item, off, an SMTP failure, a message that is no queued mail, the site root), `QueueTicketNotificationsHandlerTests.The_broadcast_s_mail_is_rendered_for_a_new_ticket_and_the_culture_is_left_as_it_was`, `TicketEmailRendererTests` (a priority, tags, one project, no assignee, comments, details over and at 100 characters, a site root), `TicketDeskNotificationDeliveryRoundApiTests` (a round at start over items queued before it: SMTP, a refused SMTP send, a destination without a provider, an item not yet due, SendGrid to a stand-in, SendGrid with open tracking and unreachable, retried in the round until failed, demo mode, mail without bodies, SMTP credentials, unreadable settings, the round every interval with a fake time provider, the destination and site root reads, the empty site root without the application's settings, and the two failure log lines of DEV-15). Two earlier tests changed with the stored mail: `QueueTicketNotificationsHandlerTests.The_queued_mail_says_more_than_one_project_only_when_there_are_more_than_one` (its exact JSON now ends with the bodies the renderer gave) and `TicketDeskNotificationQueueApiTests.A_new_ticket_is_broadcast_once_per_notification_of_its_create_event_and_its_mail_names_it` (its exact JSON now checked up to the bodies, which the delivery tests check). The parity tests' two body tests were changed once after their first red run on the port, from `First` to `ShouldHaveSingleItem`, so that a missing mail fails on an assertion; the reference gate ran again after it.

## Flows

- **None**: the e-mail shows in no page of either application: it is sent in the background to a mail server, and the settings that switch it on are P-023's page; the parity tests drive the save in the browser on both, read the mail from the same local SMTP sink and the queue through the same SQL, and are its end-to-end comparison.
- **Scope with P-023**: P-022 reads the notification settings (enabled, intervals, retries, provider and its configuration, site root); P-023 owns the settings page that writes them. SendGrid delivery is kept beside SMTP: the owner rejected DEV-18 on 2026-12-10.

## Deviations

DEV-14, DEV-16, DEV-17

## Proof

- **Reference gate**: Verification green: reference gate (against the original; tests: NotificationDeliveryParityTests).
- **Seen red on the port**: `NotificationDeliveryParityTests.A_new_ticket_s_mail_is_sent_through_smtp_to_each_due_destination` assertion failed: mails should be [five mails from "TicketDesk" <helpdesk@example.com>] but was []; `NotificationDeliveryParityTests.The_mail_s_text_body_shows_the_ticket_and_its_activity` assertion failed: should have single item but had 0 items and was []; `NotificationDeliveryParityTests.The_mail_s_html_body_links_the_ticket_and_shows_its_activity` assertion failed: should have single item but had 0 items and was []; `TicketDeskNotificationDeliveryApiTests.A_new_ticket_s_mail_is_rendered_and_sent_through_smtp_at_the_next_round` assertion failed: mails should be [five mails from "TicketDesk" <helpdesk@example.com>] but was []
- **Item gate**: Verification green: roadmap item gate (integration tests: NotificationDeliveryParityTests, TicketDeskNotificationDeliveryApiTests, TicketDeskNotificationQueueApiTests, NotificationQueueParityTests).
- **Mutation**: mutation: score 98.6% (killed 211, survived 3, no coverage 0, timeout 0)

## Review

- **Verdict**: PARITY, 2026-12-15, artifacts/P-022-parity-report.md
- No flows to walk: the note's Flows holds the None line; the reviewer checked against the original's code that no page a user sees shows this item's behaviour (the e-mail test page is dropped by DEV-22, the settings page is P-023's); reference gate and item gate green in the review

## Questions

| # | Question | Answer |
|---|---|---|
| Q-1 | The original's SendGrid provider always calls SendGrid's own API (`SendGridClient(apiKey)`), so no stand-in can stand in for it on the original, and a parity test of SendGrid delivery cannot run on both. The port's SendGrid delivery is tested in process against a stand-in (`TicketDesk:SendGridHost`). Is that enough, or should a deviation record that SendGrid is tested on the port only? | Recommended: enough; no test asserts differently on the two, the in-process tests pin each rule read from the original's code. Open for the owner; nothing waits on it |
| Q-2 | The original sends the ticket e-mail's dates and times in the server's own culture (on this machine `15-12-26` and `mardi 15 décembre 2026`) while its texts are in the request's language; the port does the same (`ServerCultureSetting`). On an App Service the server's culture is the invariant one. Keep it, or propose a Change deviation that writes the dates in the request's culture? | Recommended: keep it for parity now; propose the Change with P-023 if the owner wants readable dates. Open for the owner; nothing waits on it |

## Cost

- **Start**: 2026-12-15 04:38
- **End**: 2026-12-15 08:36
- **Elapsed**: 3h 53m
- **Agent cost**: pending
- **Owner time**: pending

## Lessons for the pack

- A delivery the original runs on a minutes timer is reached in the parity tests by a one-minute interval and a wait of a round, and in process by a fake `TimeProvider` given to the hosted service's `PeriodicTimer`; items queued before the host starts make the round at start the fast in-process path.
- The mutation check's parallel lanes share fixed ports (an SMTP sink, a stand-in API): run it with `--parallel 1` when the tests listen on a port, or the lanes fail each other's tests and the score falls.
- The original's background work formats dates in the server's culture and texts in the request's: a parity test of such output compares dates in the test machine's culture, the same machine as both applications.
