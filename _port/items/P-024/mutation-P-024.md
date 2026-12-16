# Mutation check: P-024

<!-- Written by scripts/mutation-check.mjs and committed with the slice. For each survivor the build writes the classification
     ('equivalent' only when no test could ever observe the change; else 'accepted', for the reviewer to approve) and one line why;
     the classifications are kept when the check runs again. -->

mutation: score 63.6% (killed 82, survived 33, no coverage 14, timeout 0)
outside the slice: 171 (not scored)

- Base: `382d991`
- Threshold: 80%
- Report: `artifacts/mutation/P-024/` (not committed)

## Files mutated

<!-- Only the lines the slice added or modified are mutated and scored; a survivor outside them is never a reason to add a test. -->

- `src/Application/Tickets/Domain/SetupDomain.cs` lines 1-42
- `src/Application/Tickets/Handlers/CreateDatabase/CreateDatabaseHandler.cs` lines 1-41
- `src/Application/Tickets/Infrastructure/SetupInfrastructure.cs` lines 1-86
- `src/Application/Tickets/Queries/GetDatabaseState/GetDatabaseStateQuery.cs` lines 1-36
- `src/Application/Users/Handlers/SetUpAdministrator/SetUpAdministratorHandler.cs` lines 1-55
- `src/Contracts/Tickets/SetupContracts.cs` lines 1-56
- `src/Contracts/Users/UserAdministrationContracts.cs` lines 65-71
- `src/Host/TicketDesk/Api/Controllers/FirstRunSetupController.cs` lines 1-63
- `src/Host/TicketDesk/Api/Hosting/DatabaseSeeding.cs` lines 3, 21-32
- `src/Host/TicketDesk/Api/Program.cs` lines 26-32
- `src/Host/TicketDesk/Client/ClientRegistration.cs` lines 61-62, 131-133, 178-180
- `src/Host/TicketDesk/Client/Shared/SetupGate.razor` lines 1-51
- `src/Host/TicketDesk/Client/Tickets/FirstRunSetupViewModel.cs` lines 1-115
- `src/Host/TicketDesk/Client/Tickets/Pages/FirstRunSetupPage.razor.cs` lines 1-21

## Survivors

| Mutant | Status | Classification | Why |
|---|---|---|---|
| `src/Application/Tickets/Handlers/CreateDatabase/CreateDatabaseHandler.cs:26 Statement mutation` | survived | accepted | argument null guard: the owner class ruling of 2026-12-12 |
| `src/Application/Tickets/Handlers/CreateDatabase/CreateDatabaseHandler.cs:29 String mutation` | survived | accepted | the 404 problem title; the page goes home on the state, whatever the text |
| `src/Application/Tickets/Handlers/CreateDatabase/CreateDatabaseHandler.cs:34 String mutation` | survived | accepted | the 409 problem title; no page shows it, the API tests pin the status |
| `src/Application/Tickets/Handlers/CreateDatabase/CreateDatabaseHandler.cs:38 Statement mutation` | survived | accepted | a test added after the run targets it, `TicketDeskFirstRunSetupEmptyApiTests.Create_database_has_the_notification_work_read_its_settings_again`; the next mutation run is to show it killed |
| `src/Application/Tickets/Infrastructure/SetupInfrastructure.cs:38 String mutation` | survived | equivalent | the escape of a closing bracket in the database name: no database the port names holds one |
| `src/Application/Tickets/Infrastructure/SetupInfrastructure.cs:43 String mutation` | survived | equivalent | the escape of a quote in the database name: no database the port names holds one |
| `src/Application/Tickets/Infrastructure/SetupInfrastructure.cs:48 Statement mutation` | survived | accepted | the pool clear matters only after a failed open on the missing database, which no in-process test provokes; the parity test runs that path |
| `src/Application/Tickets/Infrastructure/SetupInfrastructure.cs:52 Statement mutation` | no coverage | accepted | a failing migration script; the scripts are pinned by the migration and schema tests |
| `src/Application/Tickets/Infrastructure/SetupInfrastructure.cs:52 String mutation` | no coverage | accepted | the message of a failing migration script, only in the log |
| `src/Application/Tickets/Infrastructure/SetupInfrastructure.cs:72 Block removal mutation` | no coverage | accepted | a server that does not answer, whose values the original leaves empty; no test stops the server |
| `src/Application/Users/Handlers/SetUpAdministrator/SetUpAdministratorHandler.cs:27 Statement mutation` | survived | accepted | argument null guard: the owner class ruling of 2026-12-12 |
| `src/Application/Users/Handlers/SetUpAdministrator/SetUpAdministratorHandler.cs:28 Linq method mutation (Single() to SingleOrDefault())` | survived | equivalent | the role always exists after the seed: Single and SingleOrDefault find the same row |
| `src/Application/Users/Handlers/SetUpAdministrator/SetUpAdministratorHandler.cs:30 Conditional (true) mutation` | survived | accepted | a test added after the run targets it, `TicketDeskFirstRunSetupEmptyApiTests.In_demo_mode_an_existing_user_name_becomes_administrator_and_the_demo_tickets_are_searched`; the next mutation run is to show it killed |
| `src/Application/Users/Handlers/SetUpAdministrator/SetUpAdministratorHandler.cs:46 LogicalNotExpression to un-LogicalNotExpression mutation` | no coverage | accepted | a test added after the run targets it, `TicketDeskFirstRunSetupEmptyApiTests.In_demo_mode_an_existing_user_name_becomes_administrator_and_the_demo_tickets_are_searched`; the next mutation run is to show it killed |
| `src/Application/Users/Handlers/SetUpAdministrator/SetUpAdministratorHandler.cs:46 Linq method mutation (Any() to All())` | no coverage | accepted | a test added after the run targets it, `TicketDeskFirstRunSetupEmptyApiTests.In_demo_mode_an_existing_user_name_becomes_administrator_and_the_demo_tickets_are_searched`; the next mutation run is to show it killed |
| `src/Application/Users/Handlers/SetUpAdministrator/SetUpAdministratorHandler.cs:46 Equality mutation` | no coverage | accepted | a test added after the run targets it, `TicketDeskFirstRunSetupEmptyApiTests.In_demo_mode_an_existing_user_name_becomes_administrator_and_the_demo_tickets_are_searched`; the next mutation run is to show it killed |
| `src/Application/Users/Handlers/SetUpAdministrator/SetUpAdministratorHandler.cs:47 Block removal mutation` | no coverage | accepted | a test added after the run targets it, `TicketDeskFirstRunSetupEmptyApiTests.In_demo_mode_an_existing_user_name_becomes_administrator_and_the_demo_tickets_are_searched`; the next mutation run is to show it killed |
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
| `src/Host/TicketDesk/Api/Controllers/FirstRunSetupController.cs:60 Statement mutation` | survived | accepted | a test added after the run targets it, `TicketDeskFirstRunSetupEmptyApiTests.In_demo_mode_an_existing_user_name_becomes_administrator_and_the_demo_tickets_are_searched`; the next mutation run is to show it killed |
| `src/Host/TicketDesk/Api/Controllers/FirstRunSetupController.cs:60 String mutation` | survived | accepted | an OrThrow message, only in the log of an unexpected failure |
| `src/Host/TicketDesk/Api/Hosting/DatabaseSeeding.cs:26 String mutation` | survived | accepted | an OrThrow message, only in the log of an unexpected failure |
| `src/Host/TicketDesk/Client/Tickets/FirstRunSetupViewModel.cs:44 Boolean mutation` | no coverage | accepted | a test added after the run targets it, `FirstRunSetupViewModelTests.The_gate_remembers_a_ready_database`; the next mutation run is to show it killed |
| `src/Host/TicketDesk/Client/Tickets/FirstRunSetupViewModel.cs:82 String mutation` | survived | accepted | a test added after the run targets it, `TicketDeskFirstRunSetupPageTests.The_form_starts_empty`; the next mutation run is to show it killed |
| `src/Host/TicketDesk/Client/Tickets/FirstRunSetupViewModel.cs:84 String mutation` | survived | accepted | a test added after the run targets it, `TicketDeskFirstRunSetupPageTests.The_form_starts_empty`; the next mutation run is to show it killed |
| `src/Host/TicketDesk/Client/Tickets/FirstRunSetupViewModel.cs:86 String mutation` | survived | accepted | a test added after the run targets it, `TicketDeskFirstRunSetupPageTests.The_form_starts_empty`; the next mutation run is to show it killed |
| `src/Host/TicketDesk/Client/Tickets/FirstRunSetupViewModel.cs:88 Conditional (true) mutation` | survived | accepted | a test added after the run targets it, `FirstRunSetupViewModelTests.The_server_type_names_the_edition_after_LocalDb_when_the_server_answered`; the next mutation run is to show it killed |
| `src/Host/TicketDesk/Client/Tickets/FirstRunSetupViewModel.cs:88 String mutation` | no coverage | accepted | a test added after the run targets it, `FirstRunSetupViewModelTests.The_server_type_names_the_edition_after_LocalDb_when_the_server_answered`; the next mutation run is to show it killed |
| `src/Host/TicketDesk/Client/Tickets/FirstRunSetupViewModel.cs:93 LogicalNotExpression to un-LogicalNotExpression mutation` | survived | accepted | a test added after the run targets it, `TicketDeskFirstRunSetupPageTests.With_the_setup_off_the_page_goes_home`; the next mutation run is to show it killed |
| `src/Host/TicketDesk/Client/Tickets/FirstRunSetupViewModel.cs:95 Boolean mutation` | no coverage | accepted | a test added after the run targets it, `TicketDeskFirstRunSetupPageTests.With_the_setup_off_the_page_goes_home`; the next mutation run is to show it killed |
| `src/Host/TicketDesk/Client/Tickets/FirstRunSetupViewModel.cs:98 Statement mutation` | survived | accepted | a test added after the run targets it, `TicketDeskFirstRunSetupPageTests.A_signed_in_visitor_is_signed_out_by_the_setup_page`; the next mutation run is to show it killed |
| `src/Host/TicketDesk/Client/Tickets/FirstRunSetupViewModel.cs:99 Equality mutation` | survived | accepted | a test added after the run targets it, `TicketDeskFirstRunSetupPageTests.An_anonymous_visitor_is_not_signed_out`; the next mutation run is to show it killed |
| `src/Host/TicketDesk/Client/Tickets/FirstRunSetupViewModel.cs:101 Statement mutation` | no coverage | accepted | a test added after the run targets it, `TicketDeskFirstRunSetupPageTests.A_signed_in_visitor_is_signed_out_by_the_setup_page`; the next mutation run is to show it killed |
| `src/Host/TicketDesk/Client/Tickets/FirstRunSetupViewModel.cs:104 Boolean mutation` | survived | accepted | a test added after the run targets it, `TicketDeskFirstRunSetupPageTests.With_the_setup_off_the_page_goes_home`; the next mutation run is to show it killed |
| `src/Host/TicketDesk/Client/Tickets/FirstRunSetupViewModel.cs:114 Conditional (true) mutation` | survived | accepted | a test added after the run targets it, `FirstRunSetupViewModelTests.A_failed_create_database_fails_the_page`; the next mutation run is to show it killed |
| `src/Host/TicketDesk/Client/Tickets/Pages/FirstRunSetupPage.razor.cs:16 LogicalNotExpression to un-LogicalNotExpression mutation` | survived | accepted | a test added after the run targets it, `TicketDeskFirstRunSetupPageTests.With_the_setup_off_the_page_goes_home`; the next mutation run is to show it killed |
| `src/Host/TicketDesk/Client/Tickets/Pages/FirstRunSetupPage.razor.cs:18 Statement mutation` | no coverage | accepted | a test added after the run targets it, `TicketDeskFirstRunSetupPageTests.With_the_setup_off_the_page_goes_home`; the next mutation run is to show it killed |
| `src/Host/TicketDesk/Client/Tickets/Pages/FirstRunSetupPage.razor.cs:18 String mutation` | no coverage | accepted | a test added after the run targets it, `TicketDeskFirstRunSetupPageTests.With_the_setup_off_the_page_goes_home`; the next mutation run is to show it killed |
| `src/Host/TicketDesk/Client/Tickets/Pages/FirstRunSetupPage.razor.cs:18 Boolean mutation` | no coverage | accepted | a test added after the run targets it, `TicketDeskFirstRunSetupPageTests.With_the_setup_off_the_page_goes_home`; the next mutation run is to show it killed |
