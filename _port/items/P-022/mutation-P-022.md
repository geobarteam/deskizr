# Mutation check: P-022

<!-- Written by scripts/mutation-check.mjs and committed with the slice. For each survivor the build writes the classification
     ('equivalent' only when no test could ever observe the change; else 'accepted', for the reviewer to approve) and one line why;
     the classifications are kept when the check runs again. -->

mutation: score 98.1% (killed 210, survived 4, no coverage 0, timeout 0)
outside the slice: 685 (not scored)

- Base: `bb028bf`
- Threshold: 80%
- Report: `artifacts/mutation/P-022/` (not committed)

## Files mutated

<!-- Only the lines the slice added or modified are mutated and scored; a survivor outside them is never a reason to add a test. -->

- `src/Application/Tickets/Domain/NotificationDeliveryDomain.cs` lines 1-238
- `src/Application/Tickets/Domain/NotificationQueueDomain.cs` lines 247, 264-272
- `src/Application/Tickets/Domain/TicketsDomain.cs` lines 807-810
- `src/Application/Tickets/Handlers/DeliverNotifications/DeliverNotificationsHandler.cs` lines 1-62
- `src/Application/Tickets/Handlers/QueueTicketNotifications/QueueTicketNotificationsHandler.cs` lines 4, 30-33, 39-53, 65, 77, 97-113
- `src/Application/Tickets/Infrastructure/NotificationDeliveryInfrastructure.cs` lines 1-93
- `src/Application/Tickets/Infrastructure/NotificationQueueInfrastructure.cs` lines 73-83
- `src/Application/Tickets/Queries/GetDeliverySchedule/GetDeliveryScheduleQuery.cs` lines 1-29
- `src/Application/Users/Queries/GetNotificationDestination/GetNotificationDestinationQuery.cs` lines 1-27
- `src/Contracts/Tickets/NotificationQueueContracts.cs` lines 13-27
- `src/Contracts/Users/NotificationSubscriberContracts.cs` lines 9-14
- `src/Host/TicketDesk/Api/Hosting/NotificationDeliveryService.cs` lines 1-70
- `src/Host/TicketDesk/Api/Hosting/TicketEmailHtml.razor` lines 1-125
- `src/Host/TicketDesk/Api/Hosting/TicketEmailRenderer.cs` lines 1-115
- `src/Host/TicketDesk/Api/Program.cs` lines 4, 40-46

## Survivors

| Mutant | Status | Classification | Why |
|---|---|---|---|
| `src/Application/Tickets/Domain/NotificationDeliveryDomain.cs:31 Block removal mutation` | survived | equivalent | without its block the catch falls out of the method body to the same null a message that is no queued mail gives; no caller can tell the two |
| `src/Application/Tickets/Domain/NotificationDeliveryDomain.cs:176 String mutation` | survived | accepted | the text of an exception for a corrupt provider setting; no user and no test reads the message, only that it throws |
| `src/Host/TicketDesk/Api/Hosting/NotificationDeliveryService.cs:30 String mutation` | survived | accepted | the message of the exception for a schedule that cannot be read; the log line DEV-15 asks for is asserted, the exception's own text is read by no user and no test |
| `src/Host/TicketDesk/Api/Hosting/TicketEmailRenderer.cs:81 Statement mutation` | survived | accepted | argument null guard (ArgumentNullException.ThrowIfNull), accepted as a class by roadmap Class rulings and porting BR-33 |
