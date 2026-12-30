# Mutation check: P-013

<!-- Written by scripts/mutation-check.mjs and committed with the slice. For each survivor the build writes the classification
     ('equivalent' only when no test could ever observe the change; else 'accepted', for the reviewer to approve) and one line why;
     the classifications are kept when the check runs again. -->

mutation: score 100% (killed 194, survived 0, no coverage 0, timeout 0)
outside the slice: 558 (not scored)

- Base: `ba38759`
- Threshold: 80%
- Report: `artifacts/mutation/P-013/` (not committed)

## Files mutated

<!-- Only the lines the slice added or modified are mutated and scored; a survivor outside them is never a reason to add a test. -->

- `src/Application/Tickets/Domain/TicketsDomain.cs` lines 222-238, 242-244, 246, 249, 251, 253-255, 262, 264-408, 411-417, 431-473, 477, 480, 809, 811-816, 819-824
- `src/Application/Tickets/Handlers/PerformTicketActivity/PerformTicketActivityHandler.cs` lines 2, 28-29, 48-52, 69-142
- `src/Application/Tickets/Infrastructure/TicketsInfrastructure.cs` lines 170-182
- `src/Application/Tickets/Queries/GetTicketActivityForm/GetTicketActivityFormQuery.cs` lines 51-52, 55-92, 95, 103-106
- `src/Contracts/Tickets/TicketsContracts.cs` lines 305, 319-367, 374-379
- `src/Host/TicketDesk/Api/ApiErrorMapping.cs` lines 21-22, 35-37, 39
- `src/Host/TicketDesk/Api/Controllers/TicketController.cs` lines 54-56, 67
- `src/Host/TicketDesk/Api/Program.cs` lines 32-34
- `src/Host/TicketDesk/Client/Tickets/Pages/TicketPage.razor` lines 9, 136-301, 460-462
- `src/Host/TicketDesk/Client/Tickets/TicketServiceDelegate.cs` lines 28-30, 75-80
- `src/Host/TicketDesk/Client/Tickets/TicketViewModel.cs` lines 34-40, 65-85, 89-92, 99-102, 115-129, 136, 139-144, 162-167, 178-213, 216, 223-228, 231-232

## Survivors

None.
