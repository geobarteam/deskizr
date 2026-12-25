# Mutation check: P-018

<!-- Written by scripts/mutation-check.mjs and committed with the slice. For each survivor the build writes the classification
     ('equivalent' only when no test could ever observe the change; else 'accepted', for the reviewer to approve) and one line why;
     the classifications are kept when the check runs again. -->

mutation: score 87.5% (killed 7, survived 1, no coverage 0, timeout 0)
outside the slice: 274 (not scored)

- Base: `75223f8`
- Threshold: 80%
- Run: 1
- Report: `artifacts/mutation/P-018/` (not committed)

## Files mutated

<!-- Only the lines the slice added or modified are mutated and scored; a survivor outside them is never a reason to add a test. -->

- `src/Application/Tickets/Domain/IProjectRepository.cs` lines 14
- `src/Application/Tickets/Domain/IUserSettingRepository.cs` lines 8-10
- `src/Application/Tickets/Domain/TicketWorkflow.cs` lines 94-95, 110-130
- `src/Application/Tickets/Handlers/DeleteProject/DeleteProjectHandler.cs` lines 11-13, 15-20, 38-40, 42-47, 52
- `src/Application/Tickets/Infrastructure/ProjectRepository.cs` lines 19
- `src/Application/Tickets/Infrastructure/UserSettingRepository.cs` lines 13-15
- `src/Contracts/Tickets/DeleteProject.cs` lines 3-4
- `src/Host/TicketDesk/Api/Controllers/ProjectSettingsController.cs` lines 1, 49

## Survivors

| Mutant | Status | Classification | Why |
|---|---|---|---|
| `src/Application/Tickets/Domain/TicketWorkflow.cs:120 Statement mutation` | survived | class: null-guard | the check: an argument null guard (the kit's class) |

## Kills

<!-- Per mutant the runs that killed it and the content hash of its production file then: a later run that leaves it alive
     on the same code records it as run-to-run variation. Written by the check; not edited by hand. -->

| Mutant | Runs | File hash |
|---|---|---|
| `src/Application/Tickets/Domain/TicketWorkflow.cs:110 Statement mutation` | 1 | 82c9aa0edb07 |
| `src/Application/Tickets/Domain/TicketWorkflow.cs:111 Statement mutation` | 1 | 82c9aa0edb07 |
| `src/Application/Tickets/Domain/TicketWorkflow.cs:122 Statement mutation` | 1 | 82c9aa0edb07 |
| `src/Application/Tickets/Handlers/DeleteProject/DeleteProjectHandler.cs:42 Statement mutation` | 1 | a503b7a3f548 |
| `src/Application/Tickets/Handlers/DeleteProject/DeleteProjectHandler.cs:52 Statement mutation` | 1 | a503b7a3f548 |
| `src/Application/Tickets/Infrastructure/ProjectRepository.cs:19 Equality mutation` | 1 | ba309f86f59d |
| `src/Application/Tickets/Infrastructure/UserSettingRepository.cs:14 Equality mutation` | 1 | 5c8b143001d2 |
