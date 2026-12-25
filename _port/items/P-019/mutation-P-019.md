# Mutation check: P-019

<!-- Written by scripts/mutation-check.mjs and committed with the slice. For each survivor the build writes the classification
     ('equivalent' only when no test could ever observe the change; else 'accepted', for the reviewer to approve) and one line why;
     the classifications are kept when the check runs again. -->

mutation: score 95.6% (killed 43, survived 2, no coverage 0, timeout 0)
outside the slice: 703 (not scored)

- Base: `78e5bc5`
- Threshold: 80%
- Report: `artifacts/mutation/P-019/` (not committed)

## Files mutated

<!-- Only the lines the slice added or modified are mutated and scored; a survivor outside them is never a reason to add a test. -->

- `src/Application/Tickets/Domain/TicketsDomain.cs` lines 792, 805-843, 850, 1099-1107
- `src/Application/Tickets/Handlers/UpdateApplicationSettings/UpdateApplicationSettingsHandler.cs` lines 1-42
- `src/Application/Tickets/Infrastructure/TicketsInfrastructure.cs` lines 267-275
- `src/Application/Tickets/Queries/GetApplicationSettings/GetApplicationSettingsQuery.cs` lines 1-43
- `src/Application/Users/Queries/GetRoles/GetRolesQuery.cs` lines 1-23
- `src/Contracts/Tickets/ApplicationSettingsContracts.cs` lines 1-57
- `src/Contracts/Users/UsersContracts.cs` lines 21-23
- `src/Host/TicketDesk/Api/Controllers/ApplicationSettingsController.cs` lines 1-29
- `src/Host/TicketDesk/Client/ClientRegistration.cs` lines 51-52, 112-114, 150-152
- `src/Host/TicketDesk/Client/Tickets/ApplicationSettingsViewModels.cs` lines 1-136
- `src/Host/TicketDesk/Client/Tickets/Pages/ApplicationSettingsPage.razor.cs` lines 1-15

## Survivors

| Mutant | Status | Classification | Why |
|---|---|---|---|
| `src/Application/Tickets/Domain/TicketsDomain.cs:820 Statement mutation` | survived | accepted | Argument null guard (`ArgumentNullException.ThrowIfNull(defaultNewUserRoles)`): accepted as a class (porting BR-33, roadmap Class rulings); without it a null list still throws `ArgumentNullException` in `WithPendingUsers`. Reported killed by the run of 2026-12-14 12:38 and survived by this run (12:58): the two runs disagree on this mutant only |
| `src/Host/TicketDesk/Api/Controllers/ApplicationSettingsController.cs:26 Statement mutation` | survived | accepted | Argument null guard (`ArgumentNullException.ThrowIfNull(form)`): accepted as a class (porting BR-33, roadmap Class rulings) |
