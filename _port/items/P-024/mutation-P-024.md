# Mutation check: P-024

<!-- Written by scripts/mutation-check.mjs and committed with the slice. For each survivor the build writes the classification
     ('equivalent' only when no test could ever observe the change; else 'accepted', for the reviewer to approve) and one line why;
     the classifications are kept when the check runs again. -->

mutation: score 86.1% (killed 124, survived 17, no coverage 3, timeout 0)
outside the slice: 171 (not scored)

- Base: `382d991`
- Threshold: 80%
- Report: `artifacts/mutation/P-024/` (not committed)

## Files mutated

<!-- Only the lines the slice added or modified are mutated and scored; a survivor outside them is never a reason to add a test. -->

- `src/Application/Tickets/Domain/SetupDomain.cs` lines 1-42
- `src/Application/Tickets/Handlers/CreateDatabase/CreateDatabaseHandler.cs` lines 1-49
- `src/Application/Tickets/Infrastructure/SetupInfrastructure.cs` lines 1-86
- `src/Application/Tickets/Queries/GetDatabaseState/GetDatabaseStateQuery.cs` lines 1-36
- `src/Application/Users/Handlers/SetUpAdministrator/SetUpAdministratorHandler.cs` lines 1-55
- `src/Contracts/Tickets/SetupContracts.cs` lines 1-56
- `src/Contracts/Users/UserAdministrationContracts.cs` lines 65-71
- `src/Host/TicketDesk/Api/Controllers/FirstRunSetupController.cs` lines 1-63
- `src/Host/TicketDesk/Api/Hosting/DatabaseSeeding.cs` lines 3, 21-32
- `src/Host/TicketDesk/Api/Program.cs` lines 26-32
- `src/Host/TicketDesk/Client/ClientRegistration.cs` lines 61-62, 131-133, 178-180
- `src/Host/TicketDesk/Client/Shared/SetupGate.razor` lines 1-57
- `src/Host/TicketDesk/Client/Tickets/FirstRunSetupViewModel.cs` lines 1-144
- `src/Host/TicketDesk/Client/Tickets/Pages/FirstRunSetupPage.razor.cs` lines 1-21

## Owner rulings of 2026-12-16

Central for the owner, 2026-12-16 (decision on the report of job 01M9Z4F2), option A: survivors that change only a log message are accepted as a class; survivors the evidence shows no in-process test can create are accepted one by one with that reason.

Central for the owner, 2026-12-16 (decision on the report of job 01M9ZERW), option A: after the one mutation run of the job, a survivor that has an aimed test, or that an earlier run on the same production code killed, is recorded as run-to-run variation (naming the runs) and does not hold the item; only a survivor that has neither and fits no ruling stops it.

Runs on the same production code (base `382d991`, `--parallel 1`): third (job 01M9ZB5X) 86.8%; fourth (job 01M9ZERW) 86.1%; fifth (job 01M9ZK1J, after commit `9d3ab53`, which added `GetDatabaseStateQueryTests.An_existing_database_without_tables_is_not_ready`, `GetDatabaseStateQueryTests.An_azure_sql_edition_names_the_database_as_the_azure_sql_service` and `TicketDeskFirstRunSetupEmptyApiTests.A_connection_that_attaches_a_file_names_the_file_as_the_database`; no production file changed) 86.1% (killed 124, survived 17, no coverage 3). The fifth run killed the three open survivors of the fourth (`SetupDomain.cs:26`, `SetupInfrastructure.cs:25`, `GetDatabaseStateQuery.cs:34`). The script exits red on its 3 no-coverage mutants, the same three accepted one by one below since the second run.

Run-to-run variation (survived the fifth run, killed by an earlier run on the same production code; none holds the item):
- `SetupInfrastructure.cs:17` String (the `WEBSITE_SITE_NAME` name): killed by the first, second, third and fourth runs; pinned by the empty-database state test (`AzureWebSiteName: null`)
- `SetupInfrastructure.cs:32` Equality (the instance part of the data source): killed by the third and fourth runs; pinned by `TicketDeskFirstRunSetupEmptyApiTests.An_empty_database_is_not_ready_and_its_state_names_the_server_and_the_catalog` (`SqlInstance`)
- `DatabaseSeeding.cs:26` String: killed by the fourth run; pinned by `TicketDeskFirstRunSetupEmptyApiTests.The_demo_reset_at_start_is_read_from_its_setting`

Accepted as a class, only a log message: `FirstRunSetupController.cs:55` to `:60`, `SetupInfrastructure.cs:52` String.

Accepted one by one, because no in-process test can create the case: `SetupInfrastructure.cs:48` Statement, `SetupInfrastructure.cs:52` Statement, `SetupInfrastructure.cs:72` Block removal.

Owner class ruling of 2026-12-12 (argument null guards): `CreateDatabaseHandler.cs:29`, `SetUpAdministratorHandler.cs:27`, `FirstRunSetupController.cs:48`.

Equivalent, with reason: `SetUpAdministratorHandler.cs:28`, `SetupContracts.cs:33`, `:35`, `:37`.

Open: none.

## Survivors

| Mutant | Status | Classification | Why |
|---|---|---|---|
| `src/Application/Tickets/Handlers/CreateDatabase/CreateDatabaseHandler.cs:29 Statement mutation` | survived | accepted | argument null guard: the owner class ruling of 2026-12-12 |
| `src/Application/Tickets/Infrastructure/SetupInfrastructure.cs:17 String mutation` | survived | accepted | run-to-run variation: killed by the first to fourth runs on the same production code; pinned by the empty-database state test |
| `src/Application/Tickets/Infrastructure/SetupInfrastructure.cs:32 Equality mutation` | survived | accepted | run-to-run variation: killed by the third and fourth runs on the same production code; pinned by the empty-database state test (SqlInstance) |
| `src/Application/Tickets/Infrastructure/SetupInfrastructure.cs:48 Statement mutation` | survived | accepted | the pool clear matters only after a failed open on the missing database, which no in-process test provokes; the parity test runs that path |
| `src/Application/Tickets/Infrastructure/SetupInfrastructure.cs:52 Statement mutation` | no coverage | accepted | a failing migration script; the scripts are pinned by the migration and schema tests |
| `src/Application/Tickets/Infrastructure/SetupInfrastructure.cs:52 String mutation` | no coverage | accepted | the message of a failing migration script, only in the log |
| `src/Application/Tickets/Infrastructure/SetupInfrastructure.cs:72 Block removal mutation` | no coverage | accepted | a server that does not answer, whose values the original leaves empty; no test stops the server |
| `src/Application/Users/Handlers/SetUpAdministrator/SetUpAdministratorHandler.cs:27 Statement mutation` | survived | accepted | argument null guard: the owner class ruling of 2026-12-12 |
| `src/Application/Users/Handlers/SetUpAdministrator/SetUpAdministratorHandler.cs:28 Linq method mutation (Single() to SingleOrDefault())` | survived | equivalent | the role always exists after the seed: Single and SingleOrDefault find the same row |
| `src/Contracts/Tickets/SetupContracts.cs:33 String mutation` | survived | equivalent | a default the client always overwrites: it sends every field of the form |
| `src/Contracts/Tickets/SetupContracts.cs:35 String mutation` | survived | equivalent | a default the client always overwrites: it sends every field of the form |
| `src/Contracts/Tickets/SetupContracts.cs:37 String mutation` | survived | equivalent | a default the client always overwrites: it sends every field of the form |
| `src/Host/TicketDesk/Api/Controllers/FirstRunSetupController.cs:48 Statement mutation` | survived | accepted | argument null guard: the owner class ruling of 2026-12-12 |
| `src/Host/TicketDesk/Api/Controllers/FirstRunSetupController.cs:55 String mutation` | survived | accepted | an OrThrow message, only in the log of an unexpected failure |
| `src/Host/TicketDesk/Api/Controllers/FirstRunSetupController.cs:56 String mutation` | survived | accepted | an OrThrow message, only in the log of an unexpected failure |
| `src/Host/TicketDesk/Api/Controllers/FirstRunSetupController.cs:57 String mutation` | survived | accepted | an OrThrow message, only in the log of an unexpected failure |
| `src/Host/TicketDesk/Api/Controllers/FirstRunSetupController.cs:58 String mutation` | survived | accepted | an OrThrow message, only in the log of an unexpected failure |
| `src/Host/TicketDesk/Api/Controllers/FirstRunSetupController.cs:59 String mutation` | survived | accepted | an OrThrow message, only in the log of an unexpected failure |
| `src/Host/TicketDesk/Api/Controllers/FirstRunSetupController.cs:60 String mutation` | survived | accepted | an OrThrow message, only in the log of an unexpected failure |
| `src/Host/TicketDesk/Api/Hosting/DatabaseSeeding.cs:26 String mutation` | survived | accepted | run-to-run variation: killed by the fourth run on the same production code; pinned by the demo reset setting test |
