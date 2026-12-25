# Mutation check: P-017

<!-- Written by scripts/mutation-check.mjs and committed with the slice. For each survivor the build writes the classification
     ('equivalent' only when no test could ever observe the change; else 'accepted', for the reviewer to approve) and one line why;
     the classifications are kept when the check runs again. -->

mutation: score 100% (killed 20, survived 0, no coverage 0, timeout 0)
outside the slice: 200 (not scored)

- Base: `e9d1df6e53b6`
- Threshold: 80%
- Report: `artifacts/mutation/P-017/` (not committed)

## Files mutated

<!-- Only the lines the slice added or modified are mutated and scored; a survivor outside them is never a reason to add a test. -->

- `src/Application/Tickets/Domain/SearchDomain.cs` lines 60-65
- `src/Application/Tickets/Handlers/RemoveSearchIndex/RemoveSearchIndexHandler.cs` lines 1-23
- `src/Application/Tickets/Infrastructure/SearchInfrastructure.cs` lines 34-36, 54-62, 78-82, 129-130
- `src/Contracts/Tickets/TicketsContracts.cs` lines 509-526
- `src/Host/TicketDesk/Api/Controllers/SearchManagerController.cs` lines 1-27
- `src/Host/TicketDesk/Client/ClientRegistration.cs` lines 98-100, 112, 131
- `src/Host/TicketDesk/Client/Tickets/Pages/SearchManagerPage.razor.cs` lines 1-9
- `src/Host/TicketDesk/Client/Tickets/SearchManagerViewModel.cs` lines 1-70

## Survivors

None.
