# Mutation check: P-007

<!-- Written by scripts/mutation-check.mjs and committed with the slice. For each survivor the build writes the classification
     ('equivalent' only when no test could ever observe the change; else 'accepted', for the reviewer to approve) and one line why;
     the classifications are kept when the check runs again. -->

mutation: score 83.3% (killed 5, survived 1, no coverage 0, timeout 0)
outside the slice: 91 (not scored)

- Base: `f03154e`
- Threshold: 80%
- Report: `artifacts/mutation/P-007/` (not committed)

## Files mutated

<!-- Only the lines the slice added or modified are mutated and scored; a survivor outside them is never a reason to add a test. -->

- `src/Application/Tickets/Queries/GetTagList/GetTagListQuery.cs` (whole file, new in the slice)
- `src/Contracts/Tickets/TicketsContracts.cs` lines 1-2, 11-27
- `src/Host/TicketDesk/Api/Controllers/AutoCompleteController.cs` (whole file, new in the slice)
- `src/Host/TicketDesk/Client/ClientRegistration.cs` lines 3, 8, 28, 67-69, 77
- `src/Host/TicketDesk/Client/Tickets/TicketsServiceDelegate.cs` (whole file, new in the slice)

## Survivors

| Mutant | Status | Classification | Why |
|---|---|---|---|
| `src/Application/Tickets/Queries/GetTagList/GetTagListQuery.cs:26 Statement mutation` | survived | accepted | The argument null guard (`ArgumentNullException.ThrowIfNull`): its only caller, the controller, never passes null, and without it a null fails on the next line with another exception; the owner accepted this class of survivor on 2026-12-11 (P-005, `GetOwnProfileQuery.cs:20`), with no test |

Owner decision 2026-12-12 (porting BR-32): survivors of an argument null guard and of an EF Core mapping line are accepted as a class, with no test and no per-line approval; every other survivor keeps its classification above.
