# Mutation check: P-021

<!-- Written by scripts/mutation-check.mjs and committed with the slice. For each survivor the build writes the classification
     ('equivalent' only when no test could ever observe the change; else 'accepted', for the reviewer to approve) and one line why;
     the classifications are kept when the check runs again. -->

mutation: score 82% (killed 150, survived 33, no coverage 0, timeout 0)
outside the slice: 320 (not scored)

- Base: `4b88602`
- Threshold: 80%
- Report: `artifacts/mutation/P-021/` (not committed)

## Files mutated

<!-- Only the lines the slice added or modified are mutated and scored; a survivor outside them is never a reason to add a test. -->

- `src/Application/ApplicationRegistration.cs` lines 28-30
- `src/Application/Tickets/Domain/NotificationQueueDomain.cs` lines 1-277
- `src/Application/Tickets/Handlers/CreateTicket/CreateTicketHandler.cs` lines 25-26, 34-35, 84-85
- `src/Application/Tickets/Handlers/EnsurePushNotificationSettings/EnsurePushNotificationSettingsHandler.cs` lines 1-34
- `src/Application/Tickets/Handlers/PerformTicketActivity/PerformTicketActivityHandler.cs` lines 32-33, 94-104, 107, 173
- `src/Application/Tickets/Handlers/QueueTicketNotifications/QueueTicketNotificationsHandler.cs` lines 1-91
- `src/Application/Tickets/Infrastructure/NotificationQueueInfrastructure.cs` lines 1-95
- `src/Application/Users/Domain/UsersDomain.cs` lines 260-292, 352-354
- `src/Application/Users/Handlers/EnsureBroadcastDestinations/EnsureBroadcastDestinationsHandler.cs` lines 1-41
- `src/Application/Users/Infrastructure/UsersInfrastructure.cs` lines 86-91
- `src/Application/Users/Queries/GetNotificationSubscriber/GetNotificationSubscriberQuery.cs` lines 1-30
- `src/Contracts/Tickets/NotificationQueueContracts.cs` lines 1-14
- `src/Contracts/Users/NotificationSubscriberContracts.cs` lines 1-13
- `src/Host/TicketDesk/Api/Hosting/NotificationQueueService.cs` lines 1-79
- `src/Host/TicketDesk/Api/Program.cs` lines 37

## Survivors

| Mutant | Status | Classification | Why |
|---|---|---|---|
| `src/Application/Tickets/Domain/NotificationQueueDomain.cs:133 Statement mutation` | survived | accepted | Argument null guard, accepted as a class (BR-33, roadmap Class rulings) |
| `src/Application/Tickets/Domain/NotificationQueueDomain.cs:196 Statement mutation` | survived | accepted | Argument null guard, accepted as a class (BR-33, roadmap Class rulings) |
| `src/Application/Tickets/Domain/NotificationQueueDomain.cs:197 Statement mutation` | survived | accepted | Argument null guard, accepted as a class (BR-33, roadmap Class rulings) |
| `src/Application/Tickets/Domain/NotificationQueueDomain.cs:198 Statement mutation` | survived | accepted | Argument null guard, accepted as a class (BR-33, roadmap Class rulings) |
| `src/Application/Tickets/Domain/NotificationQueueDomain.cs:227 Statement mutation` | survived | accepted | Argument null guard, accepted as a class (BR-33, roadmap Class rulings) |
| `src/Application/Tickets/Handlers/QueueTicketNotifications/QueueTicketNotificationsHandler.cs:33 Statement mutation` | survived | accepted | Argument null guard, accepted as a class (BR-33, roadmap Class rulings) |
| `src/Application/Tickets/Handlers/QueueTicketNotifications/QueueTicketNotificationsHandler.cs:37 Equality mutation` | survived | accepted | More than one project against one or more: differs only with a single project, which the demo data never has; the flag only goes into the queued JSON, read by P-022 |
| `src/Application/Tickets/Handlers/QueueTicketNotifications/QueueTicketNotificationsHandler.cs:41 Equality mutation` | survived | equivalent | With no create notification the loop adds nothing; >= only reads the broadcast settings for nothing |
| `src/Application/Tickets/Handlers/QueueTicketNotifications/QueueTicketNotificationsHandler.cs:88 Boolean mutation` | survived | equivalent | The fallback of a failed subscriber query; the query never fails (it answers the defaults for an unknown subscriber) |
| `src/Application/Tickets/Infrastructure/NotificationQueueInfrastructure.cs:16 Statement mutation` | survived | accepted | EF Core mapping line, accepted as a class (BR-33, roadmap Class rulings) |
| `src/Application/Tickets/Infrastructure/NotificationQueueInfrastructure.cs:17 Statement mutation` | survived | accepted | EF Core mapping line, accepted as a class (BR-33, roadmap Class rulings) |
| `src/Application/Tickets/Infrastructure/NotificationQueueInfrastructure.cs:19 Statement mutation` | survived | accepted | EF Core mapping line, accepted as a class (BR-33, roadmap Class rulings) |
| `src/Application/Tickets/Infrastructure/NotificationQueueInfrastructure.cs:28 Statement mutation` | survived | accepted | EF Core mapping line, accepted as a class (BR-33, roadmap Class rulings) |
| `src/Application/Tickets/Infrastructure/NotificationQueueInfrastructure.cs:29 Statement mutation` | survived | accepted | EF Core mapping line, accepted as a class (BR-33, roadmap Class rulings) |
| `src/Application/Tickets/Infrastructure/NotificationQueueInfrastructure.cs:29 String mutation` | survived | accepted | EF Core mapping line, accepted as a class (BR-33, roadmap Class rulings) |
| `src/Application/Tickets/Infrastructure/NotificationQueueInfrastructure.cs:29 String mutation` | survived | accepted | EF Core mapping line, accepted as a class (BR-33, roadmap Class rulings) |
| `src/Application/Tickets/Infrastructure/NotificationQueueInfrastructure.cs:30 Statement mutation` | survived | accepted | EF Core mapping line, accepted as a class (BR-33, roadmap Class rulings) |
| `src/Application/Tickets/Infrastructure/NotificationQueueInfrastructure.cs:39 Statement mutation` | survived | accepted | EF Core mapping line, accepted as a class (BR-33, roadmap Class rulings) |
| `src/Application/Tickets/Infrastructure/NotificationQueueInfrastructure.cs:40 Statement mutation` | survived | accepted | EF Core mapping line, accepted as a class (BR-33, roadmap Class rulings) |
| `src/Application/Tickets/Infrastructure/NotificationQueueInfrastructure.cs:40 String mutation` | survived | accepted | EF Core mapping line, accepted as a class (BR-33, roadmap Class rulings) |
| `src/Application/Tickets/Infrastructure/NotificationQueueInfrastructure.cs:40 String mutation` | survived | accepted | EF Core mapping line, accepted as a class (BR-33, roadmap Class rulings) |
| `src/Application/Tickets/Infrastructure/NotificationQueueInfrastructure.cs:41 Statement mutation` | survived | accepted | EF Core mapping line, accepted as a class (BR-33, roadmap Class rulings) |
| `src/Application/Tickets/Infrastructure/NotificationQueueInfrastructure.cs:42 Statement mutation` | survived | accepted | EF Core mapping line, accepted as a class (BR-33, roadmap Class rulings) |
| `src/Application/Tickets/Infrastructure/NotificationQueueInfrastructure.cs:43 Statement mutation` | survived | accepted | EF Core mapping line, accepted as a class (BR-33, roadmap Class rulings) |
| `src/Application/Tickets/Infrastructure/NotificationQueueInfrastructure.cs:44 Statement mutation` | survived | accepted | EF Core mapping line, accepted as a class (BR-33, roadmap Class rulings) |
| `src/Application/Tickets/Infrastructure/NotificationQueueInfrastructure.cs:45 Statement mutation` | survived | accepted | EF Core mapping line, accepted as a class (BR-33, roadmap Class rulings) |
| `src/Application/Tickets/Infrastructure/NotificationQueueInfrastructure.cs:56 Conditional (false) mutation` | survived | equivalent | With no event ids the query answers no row too; the shortcut only saves a round trip |
| `src/Application/Users/Domain/UsersDomain.cs:272 Statement mutation` | survived | accepted | Argument null guard, accepted as a class (BR-33, roadmap Class rulings) |
| `src/Application/Users/Handlers/EnsureBroadcastDestinations/EnsureBroadcastDestinationsHandler.cs:23 Statement mutation` | survived | accepted | Argument null guard, accepted as a class (BR-33, roadmap Class rulings) |
| `src/Application/Users/Handlers/EnsureBroadcastDestinations/EnsureBroadcastDestinationsHandler.cs:27 Boolean mutation` | survived | equivalent | IsEnabled of new settings is set again by SetBroadcastDestinations before the save |
| `src/Application/Users/Infrastructure/UsersInfrastructure.cs:89 Linq method mutation (Any() to All())` | survived | accepted | Any to All on a user's roles differs only for a user with several roles, of which only some are the role asked; every demo user has one role |
| `src/Application/Users/Queries/GetNotificationSubscriber/GetNotificationSubscriberQuery.cs:23 Statement mutation` | survived | accepted | Argument null guard, accepted as a class (BR-33, roadmap Class rulings) |
| `src/Application/Users/Queries/GetNotificationSubscriber/GetNotificationSubscriberQuery.cs:27 Boolean mutation` | survived | equivalent | The defaults have no destination, so on or off no item is made for such a subscriber |
