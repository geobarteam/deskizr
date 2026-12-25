# Mutation check: P-009

<!-- Written by scripts/mutation-check.mjs and committed with the slice. For each survivor the build writes the classification
     ('equivalent' only when no test could ever observe the change; else 'accepted', for the reviewer to approve) and one line why;
     the classifications are kept when the check runs again. -->

mutation: score 91.7% (killed 33, survived 3, no coverage 0, timeout 0)
outside the slice: 344 (not scored)

- Base: `eb9c322`
- Threshold: 80%
- Report: `artifacts/mutation/P-009/` (not committed)

## Files mutated

<!-- Only the lines the slice added or modified are mutated and scored; a survivor outside them is never a reason to add a test. -->

- `src/Application/Tickets/Domain/TicketListsDomain.cs` lines 369-374
- `src/Application/Tickets/Handlers/ChangeSelectedProject/ChangeSelectedProjectHandler.cs` (whole file, new in the slice)
- `src/Application/Tickets/Infrastructure/TicketsInfrastructure.cs` lines 93-99
- `src/Application/Tickets/Queries/GetProjectMenu/GetProjectMenuQuery.cs` (whole file, new in the slice)
- `src/Contracts/Tickets/TicketsContracts.cs` lines 110-139
- `src/Host/TicketDesk/Api/Controllers/NavigationController.cs` (whole file, new in the slice)
- `src/Host/TicketDesk/Client/ClientRegistration.cs` lines 32-33, 75-77, 86, 97
- `src/Host/TicketDesk/Client/Layout/MainLayout.razor` lines 5, 112-114, 117-138, 172, 205-219
- `src/Host/TicketDesk/Client/Tickets/NavigationServiceDelegate.cs` (whole file, new in the slice)
- `src/Host/TicketDesk/Client/Tickets/ProjectMenuViewModel.cs` (whole file, new in the slice)

## Survivors

| Mutant | Status | Classification | Why |
|---|---|---|---|
| `src/Host/TicketDesk/Api/Controllers/NavigationController.cs:30 Statement mutation` | survived | accepted | The null guard on the body: ASP.NET Core's model binding answers 400 to a missing body before the action, so no request reaches it with null; it is there for the analyzers (CA1062) |
| `src/Host/TicketDesk/Client/Tickets/ProjectMenuViewModel.cs:34 String mutation` | survived | equivalent | The selected name's first value: the layout shows the name only when the menu has items, which only `LoadAsync` sets, and it sets the name with them |
| `src/Host/TicketDesk/Client/Tickets/ProjectMenuViewModel.cs:45 String mutation` | survived | equivalent | The name when no item is the selected one: that happens only when there are no items, and then there is no menu to show it; the API answers a selected project that is one of the items, or 0 |

Owner decision 2026-12-12 (porting BR-32): survivors of an argument null guard and of an EF Core mapping line are accepted as a class, with no test and no per-line approval; every other survivor keeps its classification above.
