# Mutation check: P-012

<!-- Written by scripts/mutation-check.mjs and committed with the slice. For each survivor the build writes the classification
     ('equivalent' only when no test could ever observe the change; else 'accepted', for the reviewer to approve) and one line why;
     the classifications are kept when the check runs again. -->

mutation: score 99.2% (killed 120, survived 1, no coverage 0, timeout 0)
outside the slice: 504 (not scored)

- Base: `2ee3d70`
- Threshold: 80%
- Report: `artifacts/mutation/P-012/` (not committed)

## Files mutated

<!-- Only the lines the slice added or modified are mutated and scored; a survivor outside them is never a reason to add a test. -->

- `src/Application/Tickets/Domain/TicketsDomain.cs` lines 133-274, 594, 598-600
- `src/Application/Tickets/Handlers/PerformTicketActivity/PerformTicketActivityHandler.cs` lines 1-75
- `src/Application/Tickets/Infrastructure/TicketsInfrastructure.cs` lines 164, 168-170
- `src/Application/Tickets/Queries/GetTicket/GetTicketQuery.cs` lines 87
- `src/Application/Tickets/Queries/GetTicketActivityForm/GetTicketActivityFormQuery.cs` lines 1-66
- `src/Contracts/Tickets/TicketsContracts.cs` lines 302-330, 334-341
- `src/Host/TicketDesk/Api/Controllers/TicketController.cs` lines 4, 7, 51-66
- `src/Host/TicketDesk/Client/ClientRegistration.cs` lines 39-40, 111
- `src/Host/TicketDesk/Client/Tickets/Pages/TicketPage.razor` lines 7-8, 125, 130-223, 285-292
- `src/Host/TicketDesk/Client/Tickets/TicketEditor.cs` lines 74-125
- `src/Host/TicketDesk/Client/Tickets/TicketServiceDelegate.cs` lines 22-27, 55-71
- `src/Host/TicketDesk/Client/Tickets/TicketViewModel.cs` lines 21-56, 59, 61-62, 65-128, 131

## Survivors

| Mutant | Status | Classification | Why |
|---|---|---|---|
| `src/Host/TicketDesk/Client/Tickets/TicketEditor.cs:106 String mutation` | survived | accepted | The message of the guard against reading an editor that was not started, which no page reaches (the form is read only after it was rendered and its editor started); its exception is pinned, not its developer text. Accepted by the owner on 2026-12-12, no test |

The survivor at `TicketEditor.cs:120` (the module's release on dispose) of the run before is killed in this run by `CommentEditorTests.Disposing_the_started_editor_releases_its_module`, the unit test the owner asked for on 2026-12-12.
