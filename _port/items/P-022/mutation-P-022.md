# Mutation check: P-022

<!-- Written by scripts/mutation-check.mjs and committed with the slice. For each survivor the build writes the classification
     ('equivalent' only when no test could ever observe the change; else 'accepted', for the reviewer to approve) and one line why;
     the classifications are kept when the check runs again. -->

mutation: score 92.1% (killed 197, survived 16, no coverage 1, timeout 0)
outside the slice: 685 (not scored)

- Base: `bb028bf`
- Threshold: 80%
- Report: `artifacts/mutation/P-022/` (not committed)

## Files mutated

<!-- Only the lines the slice added or modified are mutated and scored; a survivor outside them is never a reason to add a test. -->

- `src/Application/Tickets/Domain/NotificationDeliveryDomain.cs` (whole file, new in the slice)
- `src/Application/Tickets/Domain/NotificationQueueDomain.cs` lines 247, 264-272
- `src/Application/Tickets/Domain/TicketsDomain.cs` lines 807-810
- `src/Application/Tickets/Handlers/DeliverNotifications/DeliverNotificationsHandler.cs` (whole file, new in the slice)
- `src/Application/Tickets/Handlers/QueueTicketNotifications/QueueTicketNotificationsHandler.cs` lines 4, 30-33, 39-53, 65, 77, 97-113
- `src/Application/Tickets/Infrastructure/NotificationDeliveryInfrastructure.cs` (whole file, new in the slice)
- `src/Application/Tickets/Infrastructure/NotificationQueueInfrastructure.cs` lines 73-83
- `src/Application/Tickets/Queries/GetDeliverySchedule/GetDeliveryScheduleQuery.cs` (whole file, new in the slice)
- `src/Application/Users/Queries/GetNotificationDestination/GetNotificationDestinationQuery.cs` (whole file, new in the slice)
- `src/Contracts/Tickets/NotificationQueueContracts.cs` lines 13-27
- `src/Contracts/Users/NotificationSubscriberContracts.cs` lines 9-14
- `src/Host/TicketDesk/Api/Hosting/NotificationDeliveryService.cs` (whole file, new in the slice)
- `src/Host/TicketDesk/Api/Hosting/TicketEmailHtml.razor` (whole file, new in the slice)
- `src/Host/TicketDesk/Api/Hosting/TicketEmailRenderer.cs` (whole file, new in the slice)
- `src/Host/TicketDesk/Api/Program.cs` lines 4, 40-46

## Survivors

| Mutant | Status | Classification | Why |
|---|---|---|---|
| `src/Application/Tickets/Domain/NotificationDeliveryDomain.cs:31 Block removal mutation` | survived | unclassified |  |
| `src/Application/Tickets/Domain/NotificationDeliveryDomain.cs:176 String mutation` | survived | unclassified |  |
| `src/Application/Tickets/Handlers/QueueTicketNotifications/QueueTicketNotificationsHandler.cs:46 Block removal mutation` | survived | unclassified |  |
| `src/Application/Tickets/Handlers/QueueTicketNotifications/QueueTicketNotificationsHandler.cs:104 String mutation` | survived | unclassified |  |
| `src/Application/Tickets/Handlers/QueueTicketNotifications/QueueTicketNotificationsHandler.cs:104 Boolean mutation` | survived | unclassified |  |
| `src/Application/Tickets/Handlers/QueueTicketNotifications/QueueTicketNotificationsHandler.cs:104 Boolean mutation` | survived | unclassified |  |
| `src/Application/Tickets/Handlers/QueueTicketNotifications/QueueTicketNotificationsHandler.cs:105 String mutation` | survived | unclassified |  |
| `src/Application/Tickets/Infrastructure/NotificationQueueInfrastructure.cs:75 String mutation` | no coverage | unclassified |  |
| `src/Host/TicketDesk/Api/Hosting/TicketEmailRenderer.cs:20 Statement mutation` | survived | unclassified |  |
| `src/Host/TicketDesk/Api/Hosting/TicketEmailRenderer.cs:37 Statement mutation` | survived | unclassified |  |
| `src/Host/TicketDesk/Api/Hosting/TicketEmailRenderer.cs:39 Conditional (false) mutation` | survived | unclassified |  |
| `src/Host/TicketDesk/Api/Hosting/TicketEmailRenderer.cs:45 Statement mutation` | survived | unclassified |  |
| `src/Host/TicketDesk/Api/Hosting/TicketEmailRenderer.cs:52 Statement mutation` | survived | unclassified |  |
| `src/Host/TicketDesk/Api/Hosting/TicketEmailRenderer.cs:59 Statement mutation` | survived | unclassified |  |
| `src/Host/TicketDesk/Api/Hosting/TicketEmailRenderer.cs:67 Statement mutation` | survived | unclassified |  |
| `src/Host/TicketDesk/Api/Hosting/TicketEmailRenderer.cs:74 Statement mutation` | survived | unclassified |  |
| `src/Host/TicketDesk/Api/Hosting/TicketEmailRenderer.cs:81 Statement mutation` | survived | unclassified |  |
