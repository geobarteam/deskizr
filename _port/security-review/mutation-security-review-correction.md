# Mutation check: security-review-correction

<!-- Written by scripts/mutation-check.mjs and committed with the slice. For each survivor the build writes the classification
     ('equivalent' only when no test could ever observe the change; else 'accepted', for the reviewer to approve) and one line why;
     the classifications are kept when the check runs again. -->

mutation: score 91.7% (killed 11, survived 1, no coverage 0, timeout 0)
outside the slice: 296 (not scored)

- Base: `2af16a9`
- Threshold: 80%
- Run: 2
- Report: `artifacts/mutation/security-review-correction/` (not committed)

## Files mutated

<!-- Only the lines the slice added or modified are mutated and scored; a survivor outside them is never a reason to add a test. -->

- `src/Application/Tickets/Infrastructure/NotificationDeliveryGateway.cs` lines 30, 32-34
- `src/Host/TicketDesk/Api/Hosting/NotificationDeliveryService.cs` lines 56-57, 91-92
- `src/Host/TicketDesk/Client/Tickets/DataManagementServiceDelegate.cs` lines 1, 4, 14-26
- `src/Host/TicketDesk/Client/Tickets/DataManagementViewModel.cs` lines 2, 6, 8-11, 16-19, 23, 31-35
- `src/Host/TicketDesk/Client/Tickets/IDataManagementServiceDelegate.cs` lines 11
- `src/Host/TicketDesk/Client/Tickets/IDataManagementViewModel.cs` lines 10-18
- `src/Host/TicketDesk/Client/Tickets/Pages/DataManagementPage.razor.cs` lines 9-10
- `src/Host/TicketDesk/Client/Users/EditUserViewModel.cs` lines 73-81
- `src/Host/TicketDesk/Client/Users/IUserAdministrationServiceDelegate.cs` lines 16-17
- `src/Host/TicketDesk/Client/Users/UserAdministrationServiceDelegate.cs` lines 17-22
- `src/Host/TicketDesk/Client/Users/UserDeleteOutcome.cs` lines 1-6

## Survivors

| Mutant | Status | Classification | Why |
|---|---|---|---|
| `src/Application/Tickets/Infrastructure/NotificationDeliveryGateway.cs:30 Logical mutation` | survived | accepted: `&&` to `\|\|` differs only for an OperationCanceledException thrown while the round's token is not cancelled, or another failure thrown while it is; the platform's SmtpClient throws neither on its own (its timeout is an SmtpException, its cancellation follows the token), so no test can provoke the case without faking the client the gateway creates itself | the two ends are pinned: `NotificationDeliveryGatewayTests.The_rounds_cancellation_goes_through` (cancelled token, the exception goes through) and `NotificationDeliveryGatewayTests.A_sender_mailaddress_refuses_is_answered_as_not_sent` with the round tests (failures answered as not sent) |

## Kills

<!-- Per mutant the runs that killed it and the content hash of its production file then: a later run that leaves it alive
     on the same code records it as run-to-run variation. Written by the check; not edited by hand. -->

| Mutant | Runs | File hash |
|---|---|---|
| `src/Application/Tickets/Infrastructure/NotificationDeliveryGateway.cs:30 LogicalNotExpression to un-LogicalNotExpression mutation` | 2 | 057fb31b078f |
| `src/Host/TicketDesk/Api/Hosting/NotificationDeliveryService.cs:57 Statement mutation` | 2 | 00955d926094 |
| `src/Host/TicketDesk/Client/Tickets/DataManagementServiceDelegate.cs:18 Statement mutation` | 1, 2 | 2c40df167fc7 |
| `src/Host/TicketDesk/Client/Tickets/DataManagementServiceDelegate.cs:19 Boolean mutation` | 1, 2 | 2c40df167fc7 |
| `src/Host/TicketDesk/Client/Tickets/DataManagementServiceDelegate.cs:21 Equality mutation` | 1, 2 | 2c40df167fc7 |
| `src/Host/TicketDesk/Client/Tickets/DataManagementServiceDelegate.cs:24 Boolean mutation` | 1, 2 | 2c40df167fc7 |
| `src/Host/TicketDesk/Client/Tickets/DataManagementViewModel.cs:33 Statement mutation` | 1, 2 | ef0f9a2dc048 |
| `src/Host/TicketDesk/Client/Tickets/DataManagementViewModel.cs:35 Conditional (false) mutation` | 2 | ef0f9a2dc048 |
| `src/Host/TicketDesk/Client/Tickets/DataManagementViewModel.cs:35 Conditional (true) mutation` | 1, 2 | ef0f9a2dc048 |
| `src/Host/TicketDesk/Client/Users/EditUserViewModel.cs:77 Boolean mutation` | 1, 2 | 8a0119b10dfb |
| `src/Host/TicketDesk/Client/Users/UserAdministrationServiceDelegate.cs:18 Block removal mutation` | 1, 2 | 4d7d8540d05a |
