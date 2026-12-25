# Mutation check: security-review

<!-- Written by scripts/mutation-check.mjs and committed with the slice. For each survivor the build writes the classification
     ('equivalent' only when no test could ever observe the change; else 'accepted', for the reviewer to approve) and one line why;
     the classifications are kept when the check runs again. -->

mutation: score 94.9% (killed 37, survived 1, no coverage 1, timeout 0)
outside the slice: 346 (not scored)

- Base: `d8ac0d8`
- Threshold: 80%
- Run: 2
- Report: `artifacts/mutation/security-review/` (not committed)

## Files mutated

<!-- Only the lines the slice added or modified are mutated and scored; a survivor outside them is never a reason to add a test. -->

- `src/Application/Tickets/Domain/INotificationDeliveryGateway.cs` lines 4-7, 11
- `src/Application/Tickets/Domain/NotificationQueueRules.cs` lines 70-73
- `src/Application/Tickets/Handlers/DeliverNotifications/DeliverNotificationsHandler.cs` lines 12-13, 46
- `src/Application/Tickets/Handlers/QueueTicketNotifications/QueueTicketNotificationsHandler.cs` lines 111-112
- `src/Application/Tickets/Infrastructure/NotificationDeliveryGateway.cs` lines 5, 12, 14, 19-35, 41, 102-104
- `src/Application/Tickets/Queries/GetDatabaseState/GetDatabaseStateQuery.cs` lines 17-23
- `src/Application/Users/Domain/DemoUser.cs` lines 20-24
- `src/Application/Users/Handlers/DeleteUser/DeleteUserHandler.cs` lines 5, 31-36
- `src/Application/Users/Handlers/UpdateUserAccount/UpdateUserAccountHandler.cs` lines 34-36
- `src/Contracts/Users/DeleteUser.cs` lines 3-4
- `src/Host/TicketDesk/Api/Controllers/DataManagementController.cs` lines 25, 53, 59-63
- `src/Host/TicketDesk/Api/Controllers/FileController.cs` lines 50, 53
- `src/Host/TicketDesk/Api/Controllers/UserAdministrationController.cs` lines 48
- `src/Host/TicketDesk/Api/Hosting/DemoModeStartCheck.cs` lines 1-32
- `src/Host/TicketDesk/Api/Hosting/NotificationDeliveryService.cs` lines 85-86, 93-94
- `src/Host/TicketDesk/Api/Hosting/SecurityHeaders.cs` lines 1-23
- `src/Host/TicketDesk/Api/Hosting/TicketDeskOptions.cs` lines 14-19
- `src/Host/TicketDesk/Api/Program.cs` lines 68-69

## Survivors

| Mutant | Status | Classification | Why |
|---|---|---|---|
| `src/Application/Tickets/Domain/NotificationQueueRules.cs:73 String mutation` | no coverage | aimed test NotificationQueueTests.A_subject_is_put_on_one_line | the null subject's row, added after run 2 |
| `src/Host/TicketDesk/Api/Hosting/NotificationDeliveryService.cs:86 Statement mutation` | survived | class: not-in-process: the round's log call runs on the hosted service's own thread, after the test's host start; the in-process test `TicketDeskNotificationDeliveryRoundApiTests.A_failed_round_is_logged_with_the_exceptions_type_only` asserts the line and passes on the code, but Stryker's run does not see that thread's work as the test's | the line is pinned by that test in every ordinary run |

## Kills

<!-- Per mutant the runs that killed it and the content hash of its production file then: a later run that leaves it alive
     on the same code records it as run-to-run variation. Written by the check; not edited by hand. -->

| Mutant | Runs | File hash |
|---|---|---|
| `src/Application/Tickets/Domain/NotificationQueueRules.cs:73 Null coalescing mutation (remove left)` | 1, 2 | 63f46337e9b2 |
| `src/Application/Tickets/Infrastructure/NotificationDeliveryGateway.cs:21 Equality mutation` | 1, 2 | d5b1e918f32b |
| `src/Application/Tickets/Infrastructure/NotificationDeliveryGateway.cs:22 Block removal mutation` | 2 | d5b1e918f32b |
| `src/Application/Tickets/Infrastructure/NotificationDeliveryGateway.cs:27 Block removal mutation` | 1, 2 | d5b1e918f32b |
| `src/Application/Tickets/Infrastructure/NotificationDeliveryGateway.cs:33 Statement mutation` | 2 | d5b1e918f32b |
| `src/Application/Tickets/Infrastructure/NotificationDeliveryGateway.cs:34 Boolean mutation` | 2 | d5b1e918f32b |
| `src/Application/Tickets/Queries/GetDatabaseState/GetDatabaseStateQuery.cs:19 Logical mutation` | 1, 2 | 642f3eae8463 |
| `src/Application/Tickets/Queries/GetDatabaseState/GetDatabaseStateQuery.cs:19 LogicalNotExpression to un-LogicalNotExpression mutation` | 1, 2 | 642f3eae8463 |
| `src/Application/Tickets/Queries/GetDatabaseState/GetDatabaseStateQuery.cs:19 Negate expression` | 1, 2 | 642f3eae8463 |
| `src/Application/Tickets/Queries/GetDatabaseState/GetDatabaseStateQuery.cs:21 Boolean mutation` | 1, 2 | 642f3eae8463 |
| `src/Application/Users/Domain/DemoUser.cs:23 Logical mutation` | 1, 2 | 5657c57d25f6 |
| `src/Application/Users/Domain/DemoUser.cs:24 Linq method mutation (Any() to All())` | 1, 2 | 5657c57d25f6 |
| `src/Application/Users/Handlers/DeleteUser/DeleteUserHandler.cs:32 Logical mutation` | 2 | 949674135fe1 |
| `src/Application/Users/Handlers/DeleteUser/DeleteUserHandler.cs:32 Negate expression` | 1, 2 | 949674135fe1 |
| `src/Application/Users/Handlers/DeleteUser/DeleteUserHandler.cs:33 Block removal mutation` | 1, 2 | 949674135fe1 |
| `src/Application/Users/Handlers/UpdateUserAccount/UpdateUserAccountHandler.cs:36 String mutation` | 1, 2 | 8be2f81a9776 |
| `src/Host/TicketDesk/Api/Controllers/DataManagementController.cs:59 LogicalNotExpression to un-LogicalNotExpression mutation` | 1, 2 | ff38a3c1588c |
| `src/Host/TicketDesk/Api/Controllers/DataManagementController.cs:61 String mutation` | 2 | ff38a3c1588c |
| `src/Host/TicketDesk/Api/Controllers/FileController.cs:53 String mutation` | 1, 2 | 6998d79e5045 |
| `src/Host/TicketDesk/Api/Hosting/DemoModeStartCheck.cs:13 Statement mutation` | 2 | 91a4edfbaa84 |
| `src/Host/TicketDesk/Api/Hosting/DemoModeStartCheck.cs:15 Logical mutation` | 1, 2 | 91a4edfbaa84 |
| `src/Host/TicketDesk/Api/Hosting/DemoModeStartCheck.cs:15 LogicalNotExpression to un-LogicalNotExpression mutation` | 1, 2 | 91a4edfbaa84 |
| `src/Host/TicketDesk/Api/Hosting/DemoModeStartCheck.cs:15 Negate expression` | 1, 2 | 91a4edfbaa84 |
| `src/Host/TicketDesk/Api/Hosting/DemoModeStartCheck.cs:17 Statement mutation` | 1, 2 | 91a4edfbaa84 |
| `src/Host/TicketDesk/Api/Hosting/DemoModeStartCheck.cs:20 LogicalNotExpression to un-LogicalNotExpression mutation` | 1, 2 | 91a4edfbaa84 |
| `src/Host/TicketDesk/Api/Hosting/DemoModeStartCheck.cs:22 Statement mutation` | 1, 2 | 91a4edfbaa84 |
| `src/Host/TicketDesk/Api/Hosting/DemoModeStartCheck.cs:23 String mutation` | 1, 2 | 91a4edfbaa84 |
| `src/Host/TicketDesk/Api/Hosting/DemoModeStartCheck.cs:26 Statement mutation` | 1, 2 | 91a4edfbaa84 |
| `src/Host/TicketDesk/Api/Hosting/SecurityHeaders.cs:11 Statement mutation` | 1, 2 | c9cd02bb6359 |
| `src/Host/TicketDesk/Api/Hosting/SecurityHeaders.cs:12 Statement mutation` | 1, 2 | c9cd02bb6359 |
| `src/Host/TicketDesk/Api/Hosting/SecurityHeaders.cs:14 Statement mutation` | 1, 2 | c9cd02bb6359 |
| `src/Host/TicketDesk/Api/Hosting/SecurityHeaders.cs:16 String mutation` | 1, 2 | c9cd02bb6359 |
| `src/Host/TicketDesk/Api/Hosting/SecurityHeaders.cs:17 String mutation` | 1, 2 | c9cd02bb6359 |
| `src/Host/TicketDesk/Api/Hosting/SecurityHeaders.cs:20 Statement mutation` | 1, 2 | c9cd02bb6359 |
| `src/Host/TicketDesk/Api/Program.cs:68 Statement mutation` | 1, 2 | 87dbb9e4ef91 |
| `src/Host/TicketDesk/Api/Program.cs:69 Statement mutation` | 1, 2 | 87dbb9e4ef91 |
