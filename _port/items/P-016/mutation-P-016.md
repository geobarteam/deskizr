# Mutation check: P-016

<!-- Written by scripts/mutation-check.mjs and committed with the slice. For each survivor the build writes the classification
     ('equivalent' only when no test could ever observe the change; else 'accepted', for the reviewer to approve) and one line why;
     the classifications are kept when the check runs again. -->

mutation: score 99.1% (killed 115, survived 1, no coverage 0, timeout 0)
outside the slice: 231 (not scored)

- Base: `acff7a4`
- Threshold: 80%
- Report: `artifacts/mutation/P-016/` (not committed)

## Files mutated

<!-- Only the lines the slice added or modified are mutated and scored; a survivor outside them is never a reason to add a test. -->

- `src/Application/ApplicationRegistration.cs` lines 3, 24-27
- `src/Application/Tickets/Domain/SearchDomain.cs` (whole file, new in the slice)
- `src/Application/Tickets/Handlers/CreateTicket/CreateTicketHandler.cs` lines 25, 32-33, 81
- `src/Application/Tickets/Handlers/PerformTicketActivity/PerformTicketActivityHandler.cs` lines 23, 31-32, 94, 162
- `src/Application/Tickets/Handlers/UpdateSearchIndex/UpdateSearchIndexHandler.cs` (whole file, new in the slice)
- `src/Application/Tickets/Infrastructure/SearchInfrastructure.cs` (whole file, new in the slice)
- `src/Application/Tickets/Queries/SearchTickets/SearchTicketsQuery.cs` (whole file, new in the slice)
- `src/Contracts/Tickets/TicketsContracts.cs` lines 467-508
- `src/Host/TicketDesk/Api/Controllers/SearchController.cs` (whole file, new in the slice)
- `src/Host/TicketDesk/Api/Hosting/SearchIndexService.cs` (whole file, new in the slice)
- `src/Host/TicketDesk/Api/Program.cs` lines 32-37
- `src/Host/TicketDesk/Client/ClientRegistration.cs` lines 44, 95-97, 108, 126
- `src/Host/TicketDesk/Client/Tickets/Pages/SearchPage.razor.cs` (whole file, new in the slice)
- `src/Host/TicketDesk/Client/Tickets/SearchServiceDelegate.cs` (whole file, new in the slice)
- `src/Host/TicketDesk/Client/Tickets/SearchViewModel.cs` (whole file, new in the slice)

## Survivors

| Mutant | Status | Classification | Why |
|---|---|---|---|
| `src/Application/Tickets/Queries/SearchTickets/SearchTicketsQuery.cs:52 Conditional (false) mutation` | survived | equivalent | `userId is null` to `false`: no null ever reaches `Name`: the assigned user is passed only when not empty, and the owner and the last updater are required columns (`Ticket.Owner`, `Ticket.LastUpdateBy`, NOT NULL in the schema), so the null branch is never taken |
