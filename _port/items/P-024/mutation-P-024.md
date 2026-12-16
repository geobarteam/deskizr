# Mutation check: P-024

<!-- Written by scripts/mutation-check.mjs and committed with the slice. For each survivor the build writes the classification
     ('equivalent' only when no test could ever observe the change; else 'accepted', for the reviewer to approve) and one line why;
     the classifications are kept when the check runs again. -->

mutation: score 76.4% (killed 110, survived 30, no coverage 4, timeout 0)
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

Central for the owner, 2026-12-16 (decision on the report of job 01M9Z4F2), option A: survivors that change only a log message are accepted as a class, like the exception-message-text class of 2026-12-15; survivors the evidence shows no in-process test can create are accepted one by one with that reason; the score stays recorded as 76.4%. A survivor that fits neither reason is open, and P-024 stays `in progress`.

Accepted as a class, only a log message:
- `FirstRunSetupController.cs:55`, `:56`, `:57`, `:58`, `:59`, `:60` String mutations (OrThrow messages)
- `DatabaseSeeding.cs:26` String mutation (OrThrow message)
- `SetupInfrastructure.cs:52` String mutation (the message of a failing migration script)

Accepted one by one, because no in-process test can create the case:
- `SetupInfrastructure.cs:32` Conditional (false): every test server is a default instance, so there is never a named instance
- `SetupInfrastructure.cs:48` Statement: the pool clear matters only after a failed open, which no in-process test provokes
- `SetupInfrastructure.cs:52` Statement: a failing migration script; the shipped scripts do not fail
- `SetupInfrastructure.cs:57` String: `master` is the login's default database on every test server
- `SetupInfrastructure.cs:72` Block removal: a server that does not answer; no test stops the server
- `FirstRunSetupPage.razor.cs:18` String: bUnit's navigation starts at the root, so "/" and "" leave the same address

Already settled before this ruling: the argument null guards `CreateDatabaseHandler.cs:29`, `SetUpAdministratorHandler.cs:27` and `FirstRunSetupController.cs:48` (class ruling of 2026-12-12), and the four marked `equivalent`.

Open, because they fit neither reason (the evidence shows an in-process test could kill them, or the aimed test has not been seen killing them):
- `CreateDatabaseHandler.cs:32` and `:37` String: the problem titles of the 404 and 409, which an API test could assert
- `CreateDatabaseHandler.cs:40` Equality: an aimed test was added but not run in a mutation run
- `SetupInfrastructure.cs:38` and `:43` String: a test could name a database that holds a bracket or a quote
- `SetUpAdministratorHandler.cs:46` Any to All: a test could seed a user who holds TdAdministrators and another role
- `SetUpAdministratorHandler.cs:52` Statement: the save, hidden by a later save in the same unit of work; a test of the handler alone could see it
- `Program.cs:31` String: an in-process test could start the API with the demo reset on
- `FirstRunSetupViewModel.cs:27` Block removal: a fake can throw `ApiRequestException`
- `FirstRunSetupViewModel.cs:121`, `:127`, `:143`: aimed tests were added but not run in a mutation run
- `FirstRunSetupPage.razor.cs:18` Boolean: bUnit's navigation manager records whether the history entry was replaced

## Survivors

| Mutant | Status | Classification | Why |
|---|---|---|---|
| `src/Application/Tickets/Handlers/CreateDatabase/CreateDatabaseHandler.cs:29 Statement mutation` | survived | accepted | argument null guard: the owner class ruling of 2026-12-12 |
| `src/Application/Tickets/Handlers/CreateDatabase/CreateDatabaseHandler.cs:32 String mutation` | survived | accepted | the title of the 404 with the setup off; the client never shows it (the page goes home), the status is pinned by `TicketDeskFirstRunSetupApiTests.With_setup_disabled_the_setup_is_refused` |
| `src/Application/Tickets/Handlers/CreateDatabase/CreateDatabaseHandler.cs:37 String mutation` | survived | accepted | the title of the 409 once ready (DEV-20); the page never offers the form then and shows the error page on it, the status is pinned by `TicketDeskFirstRunSetupApiTests.Create_database_is_refused_once_the_database_is_ready_and_the_user_is_kept` |
| `src/Application/Tickets/Handlers/CreateDatabase/CreateDatabaseHandler.cs:40 Equality mutation` | survived | accepted | the rule's boundary (DEV-41), observable: the aimed test `CreateDatabaseHandlerTests.A_password_of_fewer_than_5_characters_is_refused_before_the_database_is_made` (4 refused, 5 made) was added after this run, without a second full run |
| `src/Application/Tickets/Infrastructure/SetupInfrastructure.cs:32 Conditional (false) mutation` | survived | accepted | the instance name of a named SQL Server instance; every test server is a default instance, so the instance is always none |
| `src/Application/Tickets/Infrastructure/SetupInfrastructure.cs:38 String mutation` | survived | accepted | the escape of a closing bracket in the database name: no database a test names holds one (classified equivalent before; this run killed another mutant of the line, so it is accepted, not equivalent) |
| `src/Application/Tickets/Infrastructure/SetupInfrastructure.cs:43 String mutation` | survived | accepted | the escape of a quote in the database name: no database a test names holds one (classified equivalent before; this run killed another mutant of the line, so it is accepted, not equivalent) |
| `src/Application/Tickets/Infrastructure/SetupInfrastructure.cs:48 Statement mutation` | survived | accepted | the pool clear matters only after a failed open on the missing database, which no in-process test provokes; the parity test runs that path |
| `src/Application/Tickets/Infrastructure/SetupInfrastructure.cs:52 Statement mutation` | no coverage | accepted | a failing migration script; the scripts are pinned by the migration and schema tests |
| `src/Application/Tickets/Infrastructure/SetupInfrastructure.cs:52 String mutation` | no coverage | accepted | the message of a failing migration script, only in the log |
| `src/Application/Tickets/Infrastructure/SetupInfrastructure.cs:57 String mutation` | survived | accepted | the server-level connection's catalog, `master`; with an empty catalog the login's default database, `master` on every test server, is used, so no test here can tell them apart |
| `src/Application/Tickets/Infrastructure/SetupInfrastructure.cs:72 Block removal mutation` | no coverage | accepted | a server that does not answer, whose values the original leaves empty; no test stops the server |
| `src/Application/Users/Handlers/SetUpAdministrator/SetUpAdministratorHandler.cs:27 Statement mutation` | survived | accepted | argument null guard: the owner class ruling of 2026-12-12 |
| `src/Application/Users/Handlers/SetUpAdministrator/SetUpAdministratorHandler.cs:28 Linq method mutation (Single() to SingleOrDefault())` | survived | equivalent | the role always exists after the seed: Single and SingleOrDefault find the same row |
| `src/Application/Users/Handlers/SetUpAdministrator/SetUpAdministratorHandler.cs:46 Linq method mutation (Any() to All())` | survived | accepted | still alive after the demo test: for a user without TdAdministrators (every demo user the setup can name but the administrator) Any and All both say no; only a user holding TdAdministrators beside another role would tell them apart, and the demo seed has none |
| `src/Application/Users/Handlers/SetUpAdministrator/SetUpAdministratorHandler.cs:52 Statement mutation` | survived | accepted | the save; the controller next saves the push notification settings in the same unit of work, which writes the administrator too |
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
| `src/Host/TicketDesk/Api/Hosting/DatabaseSeeding.cs:26 String mutation` | survived | accepted | an OrThrow message, only in the log of an unexpected failure |
| `src/Host/TicketDesk/Api/Program.cs:31 String mutation` | survived | accepted | the key of the demo data's reset at start (P-021's setting, read here only to hand it to the seed); no in-process test starts the API with it on |
| `src/Host/TicketDesk/Client/Tickets/FirstRunSetupViewModel.cs:27 Block removal mutation` | no coverage | accepted | the API that cannot be reached at all (Refit's `ApiRequestException`); the in-process tests always fake an answering API, and the feature gate's whole-client tests take the path without asserting on it |
| `src/Host/TicketDesk/Client/Tickets/FirstRunSetupViewModel.cs:121 Boolean mutation` | survived | accepted | observable: the aimed test `FirstRunSetupViewModelTests.With_the_setup_on_the_page_loads` was added after this run, without a second full run |
| `src/Host/TicketDesk/Client/Tickets/FirstRunSetupViewModel.cs:127 Linq method mutation (All() to Any())` | survived | accepted | observable (DEV-41): the aimed test `FirstRunSetupViewModelTests.A_refusal_beside_the_password_fails_the_page` was added after this run, without a second full run |
| `src/Host/TicketDesk/Client/Tickets/FirstRunSetupViewModel.cs:143 Conditional (true) mutation` | survived | accepted | observable: the aimed test `FirstRunSetupViewModelTests.A_state_the_api_cannot_give_fails_the_page` was added after this run, without a second full run |
| `src/Host/TicketDesk/Client/Tickets/Pages/FirstRunSetupPage.razor.cs:18 String mutation` | survived | accepted | still alive after `TicketDeskFirstRunSetupPageTests.With_the_setup_off_the_page_goes_home`: bUnit's navigation starts at the root, so going to "/" and going to "" leave the same address |
| `src/Host/TicketDesk/Client/Tickets/Pages/FirstRunSetupPage.razor.cs:18 Boolean mutation` | survived | accepted | the history entry replaced or pushed; the page test asserts the address, not the browser history, so it cannot tell them apart; nothing a user sees but the Back button |
