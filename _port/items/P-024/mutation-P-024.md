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

## Owner ruling of 2026-12-16

Central for the owner, 2026-12-16 (decision on the report of job 01M9Z4F2), option A: survivors that change only a log message are accepted as a class, like the exception-message-text class of 2026-12-15; survivors the evidence shows no in-process test can create are accepted one by one with that reason. A survivor that fits neither reason is open, and P-024 stays `in progress`.

Third run (2026-12-16, job 01M9ZB5X, `--parallel 1`, once): 86.8% (killed 125, survived 16, no coverage 3); one survivor open, `SetupInfrastructure.cs:43`.

Fourth run (2026-12-16, job 01M9ZERW, `--parallel 1`, once, after commit `e81e7cf`, which added `TicketDeskFirstRunSetupEmptyApiTests.An_existing_empty_database_with_a_quote_and_a_bracket_is_found_and_brought_to_the_schema`; no production file changed): 86.1% (killed 124, survived 17, no coverage 3). The new test killed `SetupInfrastructure.cs:43`, and `DatabaseSeeding.cs:26` was killed too. Three mutants the third run had killed survived this run, with the same production code: `SetupDomain.cs:26`, `SetupInfrastructure.cs:25` and `GetDatabaseStateQuery.cs:34`. Each is a case a test can observe, so none fits the ruling: they are open, and P-024 stays `in progress`.

Accepted as a class, only a log message:
- `FirstRunSetupController.cs:55`, `:56`, `:57`, `:58`, `:59`, `:60` String mutations (OrThrow messages)
- `SetupInfrastructure.cs:52` String mutation (the message of a failing migration script)

Accepted one by one, because no in-process test can create the case:
- `SetupInfrastructure.cs:48` Statement: the pool clear matters only after a failed open, which no in-process test provokes
- `SetupInfrastructure.cs:52` Statement: a failing migration script; the shipped scripts do not fail
- `SetupInfrastructure.cs:72` Block removal: a server that does not answer; no test stops the server

Owner class ruling of 2026-12-12 (argument null guards): `CreateDatabaseHandler.cs:29`, `SetUpAdministratorHandler.cs:27`, `FirstRunSetupController.cs:48`.

Equivalent, with reason: `SetUpAdministratorHandler.cs:28` and `SetupContracts.cs:33`, `:35`, `:37` (rows below).

Open, because it fits neither reason:
- `SetupDomain.cs:26` Equality (`TableCount > 0` to `>= 0`): an existing database without tables would read as ready; a test that reads the state of an existing empty database (expects not ready) would kill it.
- `SetupInfrastructure.cs:25` String: the attached-file flag; every test's connection names a catalog, none an `AttachDBFilename`; a test whose connection string attaches a file would kill it.
- `GetDatabaseStateQuery.cs:34` Conditional (false): the Azure SQL service name; no test's edition names Azure; a unit test of the query with a gateway that answers an Azure edition would kill it.

## Survivors

| Mutant | Status | Classification | Why |
|---|---|---|---|
| `src/Application/Tickets/Domain/SetupDomain.cs:26 Equality mutation` | survived | accepted | open (fits neither reason of the ruling of 2026-12-16): an existing empty database would read as ready; killed by the third run, survived the fourth with the same code; a test reading an existing empty database's state would kill it |
| `src/Application/Tickets/Handlers/CreateDatabase/CreateDatabaseHandler.cs:29 Statement mutation` | survived | accepted | argument null guard: the owner class ruling of 2026-12-12 |
| `src/Application/Tickets/Infrastructure/SetupInfrastructure.cs:25 String mutation` | survived | accepted | open (fits neither reason of the ruling of 2026-12-16): the attached-file flag; no test's connection attaches a file; killed by the third run, survived the fourth with the same code |
| `src/Application/Tickets/Infrastructure/SetupInfrastructure.cs:48 Statement mutation` | survived | accepted | the pool clear matters only after a failed open on the missing database, which no in-process test provokes; the parity test runs that path |
| `src/Application/Tickets/Infrastructure/SetupInfrastructure.cs:52 Statement mutation` | no coverage | accepted | a failing migration script; the scripts are pinned by the migration and schema tests |
| `src/Application/Tickets/Infrastructure/SetupInfrastructure.cs:52 String mutation` | no coverage | accepted | the message of a failing migration script, only in the log |
| `src/Application/Tickets/Infrastructure/SetupInfrastructure.cs:72 Block removal mutation` | no coverage | accepted | a server that does not answer, whose values the original leaves empty; no test stops the server |
| `src/Application/Tickets/Queries/GetDatabaseState/GetDatabaseStateQuery.cs:34 Conditional (false) mutation` | survived | accepted | open (fits neither reason of the ruling of 2026-12-16): the Azure SQL service name; no test's edition names Azure; a unit test with a gateway answering an Azure edition would kill it; killed by the third run, survived the fourth with the same code |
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
