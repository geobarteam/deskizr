# Mutation check: P-010

<!-- Written by scripts/mutation-check.mjs and committed with the slice. For each survivor the build writes the classification
     ('equivalent' only when no test could ever observe the change; else 'accepted', for the reviewer to approve) and one line why;
     the classifications are kept when the check runs again. -->

mutation: score 96% (killed 144, survived 6, no coverage 0, timeout 1)
outside the slice: 245 (not scored)

- Base: `54ab7d0`
- Threshold: 80%
- Report: `artifacts/mutation/P-010/` (not committed)

## Files mutated

<!-- Only the lines the slice added or modified are mutated and scored; a survivor outside them is never a reason to add a test. -->

- `src/Application/Tickets/Domain/TicketsDomain.cs` lines 14-17, 20-34, 37, 40-174, 247-248
- `src/Application/Tickets/Handlers/ChangeTicketSubscription/ChangeTicketSubscriptionHandler.cs` (whole file, new in the slice)
- `src/Application/Tickets/Infrastructure/TicketsInfrastructure.cs` lines 3, 36-98
- `src/Application/Tickets/Queries/GetTicket/GetTicketQuery.cs` (whole file, new in the slice)
- `src/Contracts/Tickets/TicketsContracts.cs` lines 128-192
- `src/Host/TicketDesk/Api/Controllers/TicketController.cs` (whole file, new in the slice)
- `src/Host/TicketDesk/Api/Program.cs` lines 3, 25-31
- `src/Host/TicketDesk/Client/ClientRegistration.cs` lines 34-35, 80-82, 92, 104
- `src/Host/TicketDesk/Client/Tickets/Pages/TicketPage.razor` (whole file, new in the slice)
- `src/Host/TicketDesk/Client/Tickets/TicketServiceDelegate.cs` (whole file, new in the slice)
- `src/Host/TicketDesk/Client/Tickets/TicketViewModel.cs` (whole file, new in the slice)

## Survivors

| Mutant | Status | Classification | Why |
|---|---|---|---|
| `src/Application/Tickets/Domain/TicketsDomain.cs:93 OrAssignmentExpression to ExclusiveOrAssignmentExpression mutation` | survived | equivalent | No flag of SupplyMoreInfo or CancelMoreInfo is set before this line, so an exclusive or sets the same bits as the or |
| `src/Application/Tickets/Domain/TicketsDomain.cs:102 OrAssignmentExpression to ExclusiveOrAssignmentExpression mutation` | survived | equivalent | ReOpen is set nowhere before this line, so an exclusive or sets the same bit as the or |
| `src/Application/Tickets/Domain/TicketsDomain.cs:107 OrAssignmentExpression to ExclusiveOrAssignmentExpression mutation` | survived | equivalent | Close is set nowhere before this line, so an exclusive or sets the same bit as the or |
| `src/Application/Tickets/Handlers/ChangeTicketSubscription/ChangeTicketSubscriptionHandler.cs:23 Statement mutation` | survived | accepted | The null guard on the command: the controller always builds it, so no call reaches the handler with null; it is there for the analyzers (CA1062) |
| `src/Application/Tickets/Queries/GetTicket/GetTicketQuery.cs:55 Conditional (true) mutation` | survived | equivalent | The project is shown when any project exists; a ticket that exists belongs to a project (its foreign key), so a project always exists when this line runs |
| `src/Host/TicketDesk/Client/Tickets/TicketServiceDelegate.cs:28 Block removal mutation` | survived | equivalent | Without its statement the catch block ends the lambda with the default value, null, which is what the statement returns |

Owner decision 2026-12-12 (porting BR-32): survivors of an argument null guard and of an EF Core mapping line are accepted as a class, with no test and no per-line approval; every other survivor keeps its classification above.
