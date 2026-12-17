# Mutation check: P-025

<!-- Written by scripts/mutation-check.mjs and committed with the slice. For each survivor the build writes the classification
     ('equivalent' only when no test could ever observe the change; else 'accepted', for the reviewer to approve) and one line why;
     the classifications are kept when the check runs again. -->

mutation: score 62.5% (killed 40, survived 24, no coverage 0, timeout 0)
outside the slice: 961 (not scored)

- Base: `812650c`
- Threshold: 80%
- Report: `artifacts/mutation/P-025/` (not committed)

## Files mutated

<!-- Only the lines the slice added or modified are mutated and scored; a survivor outside them is never a reason to add a test. -->

- `src/Application/Tickets/Domain/TicketsDomain.cs` lines 1105-1110
- `src/Application/Tickets/Handlers/RemoveAllData/RemoveAllDataHandler.cs` lines 1-38
- `src/Application/Tickets/Infrastructure/TicketsInfrastructure.cs` lines 298-310
- `src/Application/Users/Domain/UsersDomain.cs` lines 371-381, 411-419
- `src/Application/Users/Handlers/RemoveUsers/RemoveUsersHandler.cs` lines 1-28
- `src/Application/Users/Handlers/ResetCaches/ResetCachesHandler.cs` lines 1-24
- `src/Application/Users/Handlers/SeedUsers/SeedUsersHandler.cs` lines 35-36
- `src/Application/Users/Handlers/SetUpDemoNotificationSettings/SetUpDemoNotificationSettingsHandler.cs` lines 1-44
- `src/Application/Users/Infrastructure/UsersInfrastructure.cs` lines 9, 111-124, 134-139
- `src/Contracts/Tickets/TicketsContracts.cs` lines 527-548
- `src/Contracts/Users/UsersContracts.cs` lines 6-8, 10-25
- `src/Host/TicketDesk/Api/Controllers/DataManagementController.cs` lines 1-85
- `src/Host/TicketDesk/Client/ClientRegistration.cs` lines 119-121, 149, 170
- `src/Host/TicketDesk/Client/Tickets/DataManagementViewModel.cs` lines 1-70
- `src/Host/TicketDesk/Client/Tickets/Pages/DataManagementPage.razor.cs` lines 1-9

## The run and the rulings

One run, as the job allows (job 01MA1FVGW208200M25AX97KZ8K, 2026-12-17 09:16-10:03, `--parallel 1`, base `812650c`, production code of commit `d19c6f7`). The script exits red: the score 62.5% is below the threshold 80%. Of its 24 survivors:

- Owner class ruling of 2026-12-12 (argument null guards), 3: `RemoveUsersHandler.cs:24`, `DataManagementController.cs:40`, `DataManagementController.cs:55`.
- Central's class ruling of 2026-12-16 (a change of a log message only: an `OrThrow` text, seen only in the log of an unexpected failure), 9: `DataManagementController.cs:41`, `:43`, `:56` String, `:58` String, `:59`, `:72` String, `:73`, `:74`, `:75`.
- Aimed tests, written after the run against the same production code (T-2: green at their first run, 2026-12-17 10:10, 18 of 18 in `TicketDeskDataManagement*`), not proven by a second mutation run, which the job does not allow; under Central's ruling of 2026-12-16 (job 01M9ZERW) a survivor with an aimed test does not hold the item, 11:
  - `TicketDeskDataManagementApiTests.Remove_tells_the_notification_work_to_read_its_settings_again`: `RemoveAllDataHandler.cs:35`.
  - `TicketDeskDataManagementApiTests.Create_sets_up_no_notification_setting_for_a_demo_address_a_destination_holds`: `SetUpDemoNotificationSettingsHandler.cs:24`, `:27`, `:30`, `UsersInfrastructure.cs:113` (three).
  - `TicketDeskDataManagementApiTests.Out_of_demo_mode_create_sets_up_the_staff_and_regular_users`: `DataManagementController.cs:58` Statement, `:58` Boolean.
  - `TicketDeskDataManagementApiTests.With_ResetDemoDataOnStartup_remove_ends_with_the_demo_data_again`: `DataManagementController.cs:34`, `:72` Statement.
- Accepted one by one, 1: `DataManagementController.cs:56` Boolean (`DemoMode: false` to `true` in "Create Demo Data"): the seed reads it only on a database without any project, which an administrator who is signed in cannot reach through the application (the Default project is never removed by either action); there the port's create also differs from the original in which project gets the tickets, recorded as the note's Q-3.

Open: none.

## Survivors

| Mutant | Status | Classification | Why |
|---|---|---|---|
| `src/Application/Tickets/Handlers/RemoveAllData/RemoveAllDataHandler.cs:35 Statement mutation` | survived | accepted | aimed test added after the run: `Remove_tells_the_notification_work_to_read_its_settings_again` (the settings signal raised) |
| `src/Application/Users/Handlers/RemoveUsers/RemoveUsersHandler.cs:24 Statement mutation` | survived | accepted | argument null guard: the owner class ruling of 2026-12-12 |
| `src/Application/Users/Handlers/SetUpDemoNotificationSettings/SetUpDemoNotificationSettingsHandler.cs:24 Logical mutation` | survived | accepted | aimed test added after the run: `Create_sets_up_no_notification_setting_for_a_demo_address_a_destination_holds` (a destination alone skips the user) |
| `src/Application/Users/Handlers/SetUpDemoNotificationSettings/SetUpDemoNotificationSettingsHandler.cs:27 Statement mutation` | survived | accepted | aimed test added after the run: `Create_sets_up_no_notification_setting_for_a_demo_address_a_destination_holds` |
| `src/Application/Users/Handlers/SetUpDemoNotificationSettings/SetUpDemoNotificationSettingsHandler.cs:30 Boolean mutation` | survived | accepted | aimed test added after the run: `Create_sets_up_no_notification_setting_for_a_demo_address_a_destination_holds` (each setting on) |
| `src/Application/Users/Infrastructure/UsersInfrastructure.cs:113 Logical mutation` | survived | accepted | aimed test added after the run: `Create_sets_up_no_notification_setting_for_a_demo_address_a_destination_holds` |
| `src/Application/Users/Infrastructure/UsersInfrastructure.cs:113 Equality mutation` | survived | accepted | aimed test added after the run: `Create_sets_up_no_notification_setting_for_a_demo_address_a_destination_holds` (the address) |
| `src/Application/Users/Infrastructure/UsersInfrastructure.cs:113 Equality mutation` | survived | accepted | aimed test added after the run: `Create_sets_up_no_notification_setting_for_a_demo_address_a_destination_holds` (the type) |
| `src/Host/TicketDesk/Api/Controllers/DataManagementController.cs:34 String mutation` | survived | accepted | aimed test added after the run: `With_ResetDemoDataOnStartup_remove_ends_with_the_demo_data_again` (the setting's name) |
| `src/Host/TicketDesk/Api/Controllers/DataManagementController.cs:40 Statement mutation` | survived | accepted | argument null guard: the owner class ruling of 2026-12-12 |
| `src/Host/TicketDesk/Api/Controllers/DataManagementController.cs:41 String mutation` | survived | accepted | an OrThrow message, only in the log of an unexpected failure: Central's class ruling of 2026-12-16 |
| `src/Host/TicketDesk/Api/Controllers/DataManagementController.cs:43 String mutation` | survived | accepted | an OrThrow message, only in the log of an unexpected failure: Central's class ruling of 2026-12-16 |
| `src/Host/TicketDesk/Api/Controllers/DataManagementController.cs:55 Statement mutation` | survived | accepted | argument null guard: the owner class ruling of 2026-12-12 |
| `src/Host/TicketDesk/Api/Controllers/DataManagementController.cs:56 Boolean mutation` | survived | accepted | read only on a database without any project, which the application cannot reach while an administrator is signed in; note Q-3 |
| `src/Host/TicketDesk/Api/Controllers/DataManagementController.cs:56 String mutation` | survived | accepted | an OrThrow message, only in the log of an unexpected failure: Central's class ruling of 2026-12-16 |
| `src/Host/TicketDesk/Api/Controllers/DataManagementController.cs:58 Statement mutation` | survived | accepted | aimed test added after the run: `Out_of_demo_mode_create_sets_up_the_staff_and_regular_users` (in demo mode the restart's seed did the same) |
| `src/Host/TicketDesk/Api/Controllers/DataManagementController.cs:58 Boolean mutation` | survived | accepted | aimed test added after the run: `Out_of_demo_mode_create_sets_up_the_staff_and_regular_users` |
| `src/Host/TicketDesk/Api/Controllers/DataManagementController.cs:58 String mutation` | survived | accepted | an OrThrow message, only in the log of an unexpected failure: Central's class ruling of 2026-12-16 |
| `src/Host/TicketDesk/Api/Controllers/DataManagementController.cs:59 String mutation` | survived | accepted | an OrThrow message, only in the log of an unexpected failure: Central's class ruling of 2026-12-16 |
| `src/Host/TicketDesk/Api/Controllers/DataManagementController.cs:72 Statement mutation` | survived | accepted | aimed test added after the run: `With_ResetDemoDataOnStartup_remove_ends_with_the_demo_data_again` (the restart's domain seed) |
| `src/Host/TicketDesk/Api/Controllers/DataManagementController.cs:72 String mutation` | survived | accepted | an OrThrow message, only in the log of an unexpected failure: Central's class ruling of 2026-12-16 |
| `src/Host/TicketDesk/Api/Controllers/DataManagementController.cs:73 String mutation` | survived | accepted | an OrThrow message, only in the log of an unexpected failure: Central's class ruling of 2026-12-16 |
| `src/Host/TicketDesk/Api/Controllers/DataManagementController.cs:74 String mutation` | survived | accepted | an OrThrow message, only in the log of an unexpected failure: Central's class ruling of 2026-12-16 |
| `src/Host/TicketDesk/Api/Controllers/DataManagementController.cs:75 String mutation` | survived | accepted | an OrThrow message, only in the log of an unexpected failure: Central's class ruling of 2026-12-16 |
