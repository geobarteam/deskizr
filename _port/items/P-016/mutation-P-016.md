# Mutation check: P-016

<!-- Written by scripts/mutation-check.mjs and committed with the slice. For each survivor the build writes the classification
     ('equivalent' only when no test could ever observe the change; else 'accepted', for the reviewer to approve) and one line why;
     the classifications are kept when the check runs again. -->

mutation: score 99.1% (killed 116, survived 1, no coverage 0, timeout 0)
outside the slice: 231 (not scored)

- Base: `acff7a4`
- Threshold: 80%
- Report: `artifacts/mutation/P-016/` (not committed)

## Files mutated

<!-- Only the lines the slice added or modified are mutated and scored; a survivor outside them is never a reason to add a test. -->

- `src/Application/ApplicationRegistration.cs` lines 3, 24-27
- `src/Application/Tickets/Domain/SearchDomain.cs` lines 1-87
- `src/Application/Tickets/Handlers/CreateTicket/CreateTicketHandler.cs` lines 25, 32-33, 81
- `src/Application/Tickets/Handlers/PerformTicketActivity/PerformTicketActivityHandler.cs` lines 23, 31-32, 94, 162
- `src/Application/Tickets/Handlers/UpdateSearchIndex/UpdateSearchIndexHandler.cs` lines 1-36
- `src/Application/Tickets/Infrastructure/SearchInfrastructure.cs` lines 1-132
- `src/Application/Tickets/Queries/SearchTickets/SearchTicketsQuery.cs` lines 1-76
- `src/Contracts/Tickets/TicketsContracts.cs` lines 467-508
- `src/Host/TicketDesk/Api/Controllers/SearchController.cs` lines 1-22
- `src/Host/TicketDesk/Api/Hosting/SearchIndexService.cs` lines 1-44
- `src/Host/TicketDesk/Api/Program.cs` lines 32-37
- `src/Host/TicketDesk/Client/ClientRegistration.cs` lines 44, 95-97, 108, 126
- `src/Host/TicketDesk/Client/Tickets/Pages/SearchPage.razor.cs` lines 1-19
- `src/Host/TicketDesk/Client/Tickets/SearchServiceDelegate.cs` lines 1-17
- `src/Host/TicketDesk/Client/Tickets/SearchViewModel.cs` lines 1-39

## Survivors

| Mutant | Status | Classification | Why |
|---|---|---|---|
| `src/Application/Tickets/Infrastructure/SearchInfrastructure.cs:126 Block removal mutation` | survived | equivalent | Without the filter the repository reads every ticket and the index update replaces each ticket's document by its id with the same content it already holds, so the index after the update is the same; only the work done differs, which no test can observe |
