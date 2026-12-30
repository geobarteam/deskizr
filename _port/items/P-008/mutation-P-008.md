# Mutation check: P-008

<!-- Written by scripts/mutation-check.mjs and committed with the slice. For each survivor the build writes the classification
     ('equivalent' only when no test could ever observe the change; else 'accepted', for the reviewer to approve) and one line why;
     the classifications are kept when the check runs again. -->

mutation: score 96.6% (killed 371, survived 13, no coverage 0, timeout 2)
outside the slice: 141 (not scored)

- Base: `5f2e43c`
- Threshold: 80%
- Report: `artifacts/mutation/P-008/` (not committed)

## Files mutated

<!-- Only the lines the slice added or modified are mutated and scored; a survivor outside them is never a reason to add a test. -->

- `src/Application/ApplicationRegistration.cs` lines 20-22
- `src/Application/Tickets/Domain/TicketListsDomain.cs` lines 1-385
- `src/Application/Tickets/Handlers/ChangeTicketListFilter/ChangeTicketListFilterHandler.cs` lines 1-38
- `src/Application/Tickets/Handlers/ChangeTicketListSort/ChangeTicketListSortHandler.cs` lines 1-38
- `src/Application/Tickets/Handlers/ResetTicketLists/ResetTicketListsHandler.cs` lines 1-27
- `src/Application/Tickets/Infrastructure/TicketsInfrastructure.cs` lines 73-92
- `src/Application/Tickets/Queries/GetTicketList/GetTicketListQuery.cs` lines 1-174
- `src/Application/Users/Queries/GetUserDisplayInfo/GetUserDisplayInfoQuery.cs` lines 1-42
- `src/Application/Users/Queries/GetUsersInRole/GetUsersInRoleQuery.cs` lines 1-31
- `src/Contracts/Tickets/TicketsContracts.cs` lines 21-109, 116-131
- `src/Contracts/Users/UsersContracts.cs` lines 9-20
- `src/Host/TicketDesk/Api/Controllers/TicketCenterController.cs` lines 1-66
- `src/Host/TicketDesk/Client/ClientRegistration.cs` lines 29-31, 90
- `src/Host/TicketDesk/Client/Tickets/Pages/TicketCenterPage.razor.cs` lines 1-63
- `src/Host/TicketDesk/Client/Tickets/TicketCenterViewModel.cs` lines 1-137
- `src/Host/TicketDesk/Client/Tickets/TicketListPager.cs` lines 1-81
- `src/Host/TicketDesk/Client/Tickets/TicketsServiceDelegate.cs` lines 11-22, 29-40

## Survivors

| Mutant | Status | Classification | Why |
|---|---|---|---|
| `src/Application/Tickets/Queries/GetTicketList/GetTicketListQuery.cs:83 Equality mutation` | survived | equivalent | `total > 0` to `>= 0`: with no ticket the page count is the ceiling of 0, which is 0 either way |
| `src/Host/TicketDesk/Api/Controllers/TicketCenterController.cs:54 Statement mutation` | survived | accepted | The argument null guard of the sort's body; ASP.NET Core's `[ApiController]` refuses a missing body with 400 before the action. The same class of survivor as P-005's and P-007's, under the owner's ruling there |
| `src/Host/TicketDesk/Client/Tickets/Pages/TicketCenterPage.razor.cs:40 String mutation` | survived | accepted | The header's responsive class `hidden-xs` (Bootstrap hides the column on a phone): layout, which the parity review does not compare (BR-28); the column name on the same line is killed by `Each_header_sorts_by_its_column` |
| `src/Host/TicketDesk/Client/Tickets/Pages/TicketCenterPage.razor.cs:42 String mutation` | survived | accepted | The header's responsive class `hidden-sm hidden-xs`: layout, as above |
| `src/Host/TicketDesk/Client/Tickets/Pages/TicketCenterPage.razor.cs:43 String mutation` | survived | accepted | The header's responsive class `hidden-sm hidden-xs`: layout, as above |
| `src/Host/TicketDesk/Client/Tickets/Pages/TicketCenterPage.razor.cs:44 String mutation` | survived | accepted | The header's responsive class `hidden-sm hidden-xs`: layout, as above |
| `src/Host/TicketDesk/Client/Tickets/Pages/TicketCenterPage.razor.cs:47 String mutation` | survived | accepted | The header's responsive class `hidden-sm hidden-xs`: layout, as above |
| `src/Host/TicketDesk/Client/Tickets/TicketCenterViewModel.cs:102 Boolean mutation` | survived | accepted | Closing the confirmation after the reset: the navigation to `/tickets` that follows sets the page's parameters again, whose `LoadAsync` closes it too, so in a browser the confirmation is closed either way; bUnit's navigation does not render the page again, so only a test of that harness could see it |
| `src/Host/TicketDesk/Client/Tickets/TicketCenterViewModel.cs:117 Statement mutation` | survived | accepted | The argument null guard of `RowClass`; the page never passes null. The same class of survivor as P-005's and P-007's, under the owner's ruling there |
| `src/Host/TicketDesk/Client/Tickets/TicketCenterViewModel.cs:127 PreIncrementExpression to PreDecrementExpression mutation` | survived | equivalent | The call's number only has to differ from every other call's: counting down gives each call a distinct number as counting up does, and the answer is shown when the number is still the counter's |
| `src/Host/TicketDesk/Client/Tickets/TicketListPager.cs:27 Block removal mutation` | survived | equivalent | The early return for no page: without it the page numbers run from 1 for none, no arrow applies (page 1 is neither after the first nor before the last of none) and no ellipsis either, so the pager is empty the same |
| `src/Host/TicketDesk/Client/Tickets/TicketListPager.cs:34 Equality mutation` | survived | equivalent | `>` to `>=` at ten pages: with exactly ten pages the window of ten starts at 1 and ends at 10 either way, so the same items are shown |
| `src/Host/TicketDesk/Client/Tickets/TicketListPager.cs:39 Equality mutation` | survived | equivalent | `>` to `>=` when the window ends on the last page: the window then starts at the page count less nine, which is where it already starts, so the same items are shown |

Owner decision 2026-12-12 (porting BR-32): survivors of an argument null guard and of an EF Core mapping line are accepted as a class, with no test and no per-line approval; every other survivor keeps its classification above.
