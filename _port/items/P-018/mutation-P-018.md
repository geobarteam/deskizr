# Mutation check: P-018

<!-- Written by scripts/mutation-check.mjs and committed with the slice. For each survivor the build writes the classification
     ('equivalent' only when no test could ever observe the change; else 'accepted', for the reviewer to approve) and one line why;
     the classifications are kept when the check runs again. -->

mutation: score 93.8% (killed 60, survived 4, no coverage 0, timeout 0)
outside the slice: 443 (not scored)

- Base: `b1a7076`
- Threshold: 80%
- Report: `artifacts/mutation/P-018/` (not committed)

## Files mutated

<!-- Only the lines the slice added or modified are mutated and scored; a survivor outside them is never a reason to add a test. -->

- `src/Application/Tickets/Domain/ProjectSettingsDomain.cs` lines 1-25
- `src/Application/Tickets/Domain/TicketListsDomain.cs` lines 373-385
- `src/Application/Tickets/Handlers/CreateProject/CreateProjectHandler.cs` lines 1-23
- `src/Application/Tickets/Handlers/DeleteProject/DeleteProjectHandler.cs` lines 1-46
- `src/Application/Tickets/Handlers/UpdateProject/UpdateProjectHandler.cs` lines 1-34
- `src/Application/Tickets/Infrastructure/TicketsInfrastructure.cs` lines 232-243
- `src/Application/Tickets/Queries/GetProjectEdit/GetProjectEditQuery.cs` lines 1-31
- `src/Application/Tickets/Queries/GetProjects/GetProjectsQuery.cs` lines 1-31
- `src/Contracts/Tickets/ProjectSettingsContracts.cs` lines 1-93
- `src/Host/TicketDesk/Api/Controllers/ProjectSettingsController.cs` lines 1-50
- `src/Host/TicketDesk/Client/ClientRegistration.cs` lines 45-50, 107-109, 122, 142-144
- `src/Host/TicketDesk/Client/Tickets/Pages/EditProjectPage.razor.cs` lines 1-14
- `src/Host/TicketDesk/Client/Tickets/Pages/NewProjectPage.razor.cs` lines 1-9
- `src/Host/TicketDesk/Client/Tickets/Pages/ProjectsPage.razor.cs` lines 1-11
- `src/Host/TicketDesk/Client/Tickets/ProjectSettingsViewModels.cs` lines 1-215

## Survivors

| Mutant | Status | Classification | Why |
|---|---|---|---|
| `src/Host/TicketDesk/Api/Controllers/ProjectSettingsController.cs:29 Statement mutation` | survived | accepted | Argument null guard (`ArgumentNullException.ThrowIfNull(form)`): accepted as a class (porting BR-33, roadmap Class rulings) |
| `src/Host/TicketDesk/Api/Controllers/ProjectSettingsController.cs:40 Statement mutation` | survived | accepted | Argument null guard (`ArgumentNullException.ThrowIfNull(form)`): accepted as a class (porting BR-33, roadmap Class rulings) |
| `src/Host/TicketDesk/Api/Controllers/ProjectSettingsController.cs:47 Statement mutation` | survived | accepted | Argument null guard (`ArgumentNullException.ThrowIfNull(choice)`): accepted as a class (porting BR-33, roadmap Class rulings) |
| `src/Host/TicketDesk/Client/Tickets/ProjectSettingsViewModels.cs:212 Statement mutation` | survived | accepted | Argument null guard (`ArgumentNullException.ThrowIfNull(result)`): accepted as a class (porting BR-33, roadmap Class rulings) |
