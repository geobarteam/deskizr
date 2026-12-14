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
- `src/Application/Tickets/Handlers/UpdateApplicationSettings/UpdateApplicationSettingsHandler.cs` (whole file, new in the slice)
- `src/Application/Tickets/Infrastructure/TicketsInfrastructure.cs` lines 267-275
- `src/Application/Tickets/Queries/GetApplicationSettings/GetApplicationSettingsQuery.cs` (whole file, new in the slice)
- `src/Application/Users/Queries/GetRoles/GetRolesQuery.cs` (whole file, new in the slice)
- `src/Contracts/Tickets/ApplicationSettingsContracts.cs` (whole file, new in the slice)
- `src/Contracts/Users/UsersContracts.cs` lines 21-23
- `src/Host/TicketDesk/Api/Controllers/ApplicationSettingsController.cs` (whole file, new in the slice)
- `src/Host/TicketDesk/Client/ClientRegistration.cs` lines 51-52, 112-114, 150-152
- `src/Host/TicketDesk/Client/Tickets/ApplicationSettingsViewModels.cs` (whole file, new in the slice)
- `src/Host/TicketDesk/Client/Tickets/Pages/ApplicationSettingsPage.razor.cs` (whole file, new in the slice)

## Survivors

| Mutant | Status | Classification | Why |
|---|---|---|---|
| `src/Host/TicketDesk/Api/Controllers/ApplicationSettingsController.cs:26 Statement mutation` | survived | accepted | Argument null guard (`ArgumentNullException.ThrowIfNull(form)`): accepted as a class (porting BR-33, roadmap Class rulings) |
| `src/Host/TicketDesk/Client/Tickets/ApplicationSettingsViewModels.cs:71 Statement mutation` | survived | accepted | `await module.DisposeAsync()` releases the script module's handle in the browser's JavaScript runtime; bUnit's fake module records no release, so no in-process test can observe it (the reference is dropped on the next line, which a test kills); for the reviewer to approve |
