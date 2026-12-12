# Mutation check: P-005

<!-- Written by scripts/mutation-check.mjs and committed with the slice. For each survivor the build writes the classification
     ('equivalent' only when no test could ever observe the change; else 'accepted', for the reviewer to approve) and one line why;
     the classifications are kept when the check runs again. -->

mutation: score 90.9% (killed 98, survived 10, no coverage 0, timeout 2)
outside the slice: 192 (not scored)

- Base: `4ac1f96`
- Threshold: 80%
- Report: `artifacts/mutation/P-005/` (not committed)

## Files mutated

<!-- Only the lines the slice added or modified are mutated and scored; a survivor outside them is never a reason to add a test. -->

- `src/Application/Users/Domain/UsersDomain.cs` lines 59-71, 205-262, 283-285
- `src/Application/Users/Handlers/ChangeOwnPassword/ChangeOwnPasswordHandler.cs` lines 1-56
- `src/Application/Users/Handlers/EditOwnProfile/EditOwnProfileHandler.cs` lines 1-57
- `src/Application/Users/Infrastructure/UsersInfrastructure.cs` lines 48-70, 95-98
- `src/Application/Users/Queries/GetOwnProfile/GetOwnProfileQuery.cs` lines 1-27
- `src/Contracts/Users/AccountContracts.cs` lines 1-97
- `src/Host/TicketDesk/Api/Controllers/AccountController.cs` lines 1-51
- `src/Host/TicketDesk/Client/ClientRegistration.cs` lines 22-24, 60-62, 69, 75-77
- `src/Host/TicketDesk/Client/Shared/Services/ServiceResult.cs` lines 40-64
- `src/Host/TicketDesk/Client/Users/AccountInputText.cs` lines 1-26
- `src/Host/TicketDesk/Client/Users/AccountServiceDelegate.cs` lines 1-36
- `src/Host/TicketDesk/Client/Users/AccountValidationSummary.razor` lines 1-58
- `src/Host/TicketDesk/Client/Users/AccountViewModels.cs` lines 1-151
- `src/Host/TicketDesk/Client/Users/CurrentUserService.cs` lines 24-26, 54-59
- `src/Host/TicketDesk/Client/Users/Pages/ChangePasswordPage.razor.cs` lines 1-13
- `src/Host/TicketDesk/Client/Users/Pages/EditProfilePage.razor.cs` lines 1-13
- `src/Host/TicketDesk/Client/Users/Pages/ManagePage.razor.cs` lines 1-13

## Survivors

| Mutant | Status | Classification | Why |
|---|---|---|---|
| `src/Application/Users/Handlers/ChangeOwnPassword/ChangeOwnPasswordHandler.cs:33 Statement mutation` | survived | accepted | The argument null guard (`ArgumentNullException.ThrowIfNull`): its only caller, the controller, never passes null, and without it a null fails on the next line with another exception; the owner accepted this class of survivor on 2026-12-11 (`AccountController.cs:47`), with no test |
| `src/Application/Users/Queries/GetOwnProfile/GetOwnProfileQuery.cs:20 Statement mutation` | survived | accepted | The argument null guard (`ArgumentNullException.ThrowIfNull`): its only caller, the controller, never passes null, and without it a null fails on the next line with another exception; the owner accepted this class of survivor on 2026-12-11 (`AccountController.cs:47`), with no test |
| `src/Host/TicketDesk/Client/Shared/Services/ServiceResult.cs:46 Statement mutation` | survived | equivalent | The null guard of the call: its only callers pass a lambda, never null, and a null would fail on the next line either way |
| `src/Host/TicketDesk/Client/Users/AccountInputText.cs:18 Statement mutation` | survived | accepted | The field's `name` attribute: the account forms post JSON from the view model (DEV-7), never the form's fields by name, so no user sees or uses it; kept as Blazor's own `InputText` renders it; approved by the owner, 2026-12-11 |
| `src/Host/TicketDesk/Client/Users/AccountInputText.cs:18 String mutation` | survived | accepted | The same `name` attribute under another attribute name: nothing reads it (DEV-7); approved by the owner, 2026-12-11 |
| `src/Host/TicketDesk/Client/Users/AccountInputText.cs:19 Statement mutation` | survived | accepted | The field's CSS classes (`form-control`, Blazor's `valid`/`invalid`): the look of a control, which the walk-through never compares (BR-28); approved by the owner, 2026-12-11 |
| `src/Host/TicketDesk/Client/Users/AccountInputText.cs:19 String mutation` | survived | accepted | The same classes under another attribute name: the look of a control only (BR-28); approved by the owner, 2026-12-11 |
| `src/Host/TicketDesk/Client/Users/AccountInputText.cs:22 Statement mutation` | survived | accepted | `SetUpdatesAttributeName("value")` lets the renderer keep the browser's own value while the user types; bUnit has no browser DOM to diverge from, so only a browser shows it, and the parity tests driven in a browser pass through it but cannot kill a mutant (out of process); approved by the owner, 2026-12-11 |
| `src/Host/TicketDesk/Client/Users/AccountInputText.cs:22 String mutation` | survived | accepted | The same, under another attribute name: only a browser shows it, as above; approved by the owner, 2026-12-11 |
| `src/Host/TicketDesk/Client/Users/AccountInputText.cs:23 Statement mutation` | survived | equivalent | The element reference capture: nothing in the client reads `Element` (no field is focused from code), so no test could observe it |

## The owner's decisions

- 2026-12-11 (Central decision 01M9J6VSKZAGNS9SNKJ0VWWGW4): the survivors `AccountInputText.cs:18`, `:19` and `:22` are approved. `src/Host/TicketDesk/Api/Controllers/AccountController.cs:47` (the edit-profile action's null guard), a survivor of an earlier run, gets no test and is an accepted survivor; in this run (after DEV-29) it is not among the survivors. The two null guards above are classified accepted under the same ruling.
- 2026-12-11 (Central decisions 01M9J6VS and 01M9JMHZ): the survivors `src/Application/Users/Handlers/ChangeOwnPassword/ChangeOwnPasswordHandler.cs:33` and `src/Application/Users/Queries/GetOwnProfile/GetOwnProfileQuery.cs:20` (the argument null guards) are accepted by the owner, like `AccountController.cs:47`, with no test.

Owner decision 2026-12-12 (porting BR-32): survivors of an argument null guard and of an EF Core mapping line are accepted as a class, with no test and no per-line approval; every other survivor keeps its classification above.
