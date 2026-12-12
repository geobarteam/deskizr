# Mutation check: P-012

<!-- Written by scripts/mutation-check.mjs and committed with the slice. For each survivor the build writes the classification
     ('equivalent' only when no test could ever observe the change; else 'accepted', for the reviewer to approve) and one line why;
     the classifications are kept when the check runs again. -->

mutation: score 98.3% (killed 119, survived 2, no coverage 0, timeout 0)
outside the slice: 504 (not scored)

- Base: `2ee3d70`
- Threshold: 80%
- Report: `artifacts/mutation/P-012/` (not committed)

## Files mutated

<!-- Only the lines the slice added or modified are mutated and scored; a survivor outside them is never a reason to add a test. -->

- `src/Application/Tickets/Domain/TicketsDomain.cs` lines 133-274, 594, 598-600
- `src/Application/Tickets/Handlers/PerformTicketActivity/PerformTicketActivityHandler.cs` (whole file, new in the slice)
- `src/Application/Tickets/Infrastructure/TicketsInfrastructure.cs` lines 164, 168-170
- `src/Application/Tickets/Queries/GetTicket/GetTicketQuery.cs` lines 87
- `src/Application/Tickets/Queries/GetTicketActivityForm/GetTicketActivityFormQuery.cs` (whole file, new in the slice)
- `src/Contracts/Tickets/TicketsContracts.cs` lines 302-330, 334-341
- `src/Host/TicketDesk/Api/Controllers/TicketController.cs` lines 4-5, 51-66
- `src/Host/TicketDesk/Client/ClientRegistration.cs` lines 39-40, 111
- `src/Host/TicketDesk/Client/Tickets/Pages/TicketPage.razor` lines 7-8, 125, 130-223, 285-292
- `src/Host/TicketDesk/Client/Tickets/TicketEditor.cs` lines 74-125
- `src/Host/TicketDesk/Client/Tickets/TicketServiceDelegate.cs` lines 22-27, 55-71
- `src/Host/TicketDesk/Client/Tickets/TicketViewModel.cs` lines 21-56, 59, 61-62, 65-128, 131

## Survivors

| Mutant | Status | Classification | Why |
|---|---|---|---|
| `src/Host/TicketDesk/Client/Tickets/TicketEditor.cs:106 String mutation` | survived | accepted | The message of the guard against reading an editor that was not started, which no page reaches (the form is read only after it was rendered and its editor started); its exception is pinned, not its developer text |
| `src/Host/TicketDesk/Client/Tickets/TicketEditor.cs:120 Statement mutation` | survived | accepted | The release of the browser's JavaScript module when the client's scope ends; bUnit's module stand-in records no release, and nothing a user sees depends on it |
