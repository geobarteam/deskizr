# Port note: P-024 First-run setup

## Item

- **Id**: P-024
- **Name**: First-run setup: on an empty database every page goes to the setup page, which shows the database state; create-database runs the schema, creates the administrator, their notification settings and the search index
- **Class**: Port

## Source paths

Here and in Target paths a code span that looks like a path (it holds a / or ends in a file extension, such as Web.config, with its lines if any) is checked as one: it exists, and so do its lines; any other code span is not read as a path.

`TicketDesk/TicketDesk.Web.Client/Controllers/FirstRunSetupController.cs`
`TicketDesk/TicketDesk.Web.Client/Infrastructure/DbSetupFilter.cs`
`TicketDesk/TicketDesk.Web.Client/Infrastructure/WhenSetupEnabledAttribute.cs`
`TicketDesk/TicketDesk.Web.Client/App_Start/DatabaseConfig.cs:30-47`
`TicketDesk/TicketDesk.Web.Client/App_Start/DatabaseConfig.cs:85-187`
`TicketDesk/TicketDesk.Web.Client/Models/SystemInfoViewModel.cs`
`TicketDesk/TicketDesk.Web.Client/Views/FirstRunSetup/Index.cshtml`
`TicketDesk/TicketDesk.Web.Client/Views/FirstRunSetup/_AzureInfo.cshtml`
`TicketDesk/TicketDesk.Web.Client/Views/FirstRunSetup/_DatabaseInfo.cshtml`
`TicketDesk/TicketDesk.Web.Client/Views/FirstRunSetup/_NewDatabase.cshtml`
`TicketDesk/TicketDesk.Web.Client/Views/FirstRunSetup/_SetupCompleteInfo.cshtml`

## Target paths

`src/Contracts/Tickets/` (SetupContracts.cs until it was split one type per file, 2026-12-17)
`src/Contracts/Users/` (UserAdministrationContracts.cs until it was split one type per file, 2026-12-17)
`src/Application/Deskizr.Application.csproj`
`src/Application/Tickets/Domain/` (SetupDomain.cs until it was split one type per file, 2026-12-17)
`src/Application/Tickets/Infrastructure/` (SetupInfrastructure.cs until it was split one type per file, 2026-12-17)
`src/Application/Tickets/Queries/GetDatabaseState/GetDatabaseStateQuery.cs`
`src/Application/Tickets/Handlers/CreateDatabase/CreateDatabaseHandler.cs`
`src/Application/Users/Handlers/SetUpAdministrator/SetUpAdministratorHandler.cs`
`src/Host/TicketDesk/Api/Controllers/FirstRunSetupController.cs`
`src/Host/TicketDesk/Api/Hosting/DatabaseSeeding.cs`
`src/Host/TicketDesk/Api/Program.cs`
`src/Host/TicketDesk/Api/appsettings.json`
`src/Host/TicketDesk/Client/App.razor`
`src/Host/TicketDesk/Client/ClientRegistration.cs`
`src/Host/TicketDesk/Client/Layout/SetupLayout.razor`
`src/Host/TicketDesk/Client/Shared/SetupGate.razor`
`src/Host/TicketDesk/Client/Tickets/FirstRunSetupViewModel.cs`
`src/Host/TicketDesk/Client/Tickets/Pages/FirstRunSetupPage.razor`
`src/Host/TicketDesk/Client/Tickets/Pages/FirstRunSetupPage.razor.cs`
`src/Test/Integration/ApiFixture.cs`
`src/Test/Integration/Parity/ParityFixture.cs`
`src/Test/Integration/Parity/FirstRunSetupParityTests.cs`
`src/Test/Integration/Tickets/TicketDeskFirstRunSetupApiTests.cs`
`src/Test/Integration/Tickets/TicketDeskFirstRunSetupPageTests.cs`
`_tools/port.mjs`

## Behaviour

| Behaviour | Source | Parity test |
|---|---|---|
| On an empty database (no database at all after the empty Reset) with setup enabled, every page of the application goes to `/first-run-setup` | `TicketDesk/TicketDesk.Web.Client/Infrastructure/DbSetupFilter.cs`, `TicketDesk/TicketDesk.Web.Client/App_Start/DatabaseConfig.cs:30-47` | `FirstRunSetupParityTests.Every_page_goes_to_setup_until_create_database_makes_the_administrator` |
| The setup page, without the layout: "TicketDesk - First-Run Setup"; Application Insights "Disabled"; Database Configuration (server type `LocalDb - <edition>`, as the original's check of `IsLocalDB` is true on any SQL Server, server name, database name, "SQL Catalog"); the Create Database form (Email, Password, Display Name) | `TicketDesk/TicketDesk.Web.Client/Views/FirstRunSetup/_DatabaseInfo.cshtml`, `TicketDesk/TicketDesk.Web.Client/Models/SystemInfoViewModel.cs` | `FirstRunSetupParityTests.Every_page_goes_to_setup_until_create_database_makes_the_administrator` |
| Create Database creates the database and its schema, the Default project and the settings, the four roles, the administrator in TdAdministrators, their e-mail notification destination, the push notification settings; the page then says the database is ready and shows Setup Complete with "Go to TicketDesk" | `TicketDesk/TicketDesk.Web.Client/Controllers/FirstRunSetupController.cs:168-240` | `FirstRunSetupParityTests.Every_page_goes_to_setup_until_create_database_makes_the_administrator` |
| After it, the pages are no longer sent to setup and the administrator signs in with the password given | `TicketDesk/TicketDesk.Web.Client/Controllers/FirstRunSetupController.cs:179-183` | `FirstRunSetupParityTests.Every_page_goes_to_setup_until_create_database_makes_the_administrator` |
| Once the database is ready, create-database is refused, an existing user name gets no new password and no role (DEV-20) | DEV-20 | port only, under DEV-20 |
| A state change from another origin is refused (DEV-7) | DEV-7 | port only |
| A password the password rules refuse (fewer than 5 characters) is refused with the rule's message before anything is made; the page names it above the form (DEV-41) | DEV-41 | port only, under DEV-41 |

## Tests

| Parity test | In-process twin | Behaviour |
|---|---|---|
| `FirstRunSetupParityTests.Every_page_goes_to_setup_until_create_database_makes_the_administrator` | `TicketDeskFirstRunSetupPageTests.A_page_goes_to_the_setup_page_while_the_database_is_not_ready` | Every page goes to the setup page on an empty database |
| `FirstRunSetupParityTests.Every_page_goes_to_setup_until_create_database_makes_the_administrator` | `TicketDeskFirstRunSetupPageTests.An_empty_database_shows_its_state_and_the_create_database_form` | The setup page, the database state and the form |
| `FirstRunSetupParityTests.Every_page_goes_to_setup_until_create_database_makes_the_administrator` | `TicketDeskFirstRunSetupEmptyApiTests.An_empty_database_is_not_ready_and_its_state_names_the_server_and_the_catalog` | The database state the API reads |
| `FirstRunSetupParityTests.Every_page_goes_to_setup_until_create_database_makes_the_administrator` | `TicketDeskFirstRunSetupEmptyApiTests.Create_database_makes_the_schema_the_administrator_and_their_settings` | Create-database: schema, administrator, notification settings, search index, a JSON request (DEV-7) |
| `FirstRunSetupParityTests.Every_page_goes_to_setup_until_create_database_makes_the_administrator` | `TicketDeskFirstRunSetupPageTests.Create_database_posts_the_form_and_shows_setup_complete` | The page after create-database |
| `FirstRunSetupParityTests.Every_page_goes_to_setup_until_create_database_makes_the_administrator` | `TicketDeskFirstRunSetupApiTests.Create_database_is_refused_once_the_database_is_ready_and_the_user_is_kept` | Refused on a ready database, no takeover of an existing user name, DEV-20 |
| `FirstRunSetupParityTests.Every_page_goes_to_setup_until_create_database_makes_the_administrator` | `TicketDeskFirstRunSetupApiTests.Create_database_from_another_origin_is_refused` | The origin check, DEV-7 |
| `FirstRunSetupParityTests.Every_page_goes_to_setup_until_create_database_makes_the_administrator` | `TicketDeskFirstRunSetupApiTests.With_setup_disabled_the_setup_is_refused` | Setup disabled: refused, as the original's `WhenSetupEnabled` sends it home |
| `FirstRunSetupParityTests.Every_page_goes_to_setup_until_create_database_makes_the_administrator` | `TicketDeskFirstRunSetupClientTests.The_state_is_read_and_create_database_is_posted_on_their_routes` | The client's routes, DEV-7 |
| `FirstRunSetupParityTests.Every_page_goes_to_setup_until_create_database_makes_the_administrator` | `TicketDeskFirstRunSetupEmptyApiTests.A_password_the_rules_refuse_is_refused_before_anything_is_made` | A refused password: 400 with the rule's message, nothing made, DEV-41 |
| `FirstRunSetupParityTests.Every_page_goes_to_setup_until_create_database_makes_the_administrator` | `TicketDeskFirstRunSetupPageTests.A_refused_password_shows_the_rules_message_and_keeps_the_form` | The page names a refused password above the form, DEV-41 |

One parity test carries every behaviour: create-database ends the empty first state the rest of the run would need. The page test `TicketDeskFirstRunSetupPageTests.A_page_shows_once_the_database_is_ready` pins the gate's other side (a ready database shows the page asked for); the gate's stub already rendered its page, so it was green from its first run. Before the red run the API's start learned to seed nothing while the setup waits (the state query, the gateway and the seed's skip), since its start failed on the missing database and every empty-database test failed on that exception instead of an assertion.

The mutation check (one run, `--parallel 1`, as the job allowed) scored 63.6%, below the threshold of 80%: the item stays `in progress` (BR-4). After it, tests were added for the survivors that a test can observe, written after the code and so never seen red (testing T-2): `TicketDeskFirstRunSetupEmptyApiTests.Create_database_has_the_notification_work_read_its_settings_again`, `TicketDeskFirstRunSetupEmptyApiTests.In_demo_mode_an_existing_user_name_becomes_administrator_and_the_demo_tickets_are_searched`, `TicketDeskFirstRunSetupPageTests.The_form_starts_empty`, `TicketDeskFirstRunSetupPageTests.With_the_setup_off_the_page_goes_home`, `TicketDeskFirstRunSetupPageTests.A_signed_in_visitor_is_signed_out_by_the_setup_page`, `TicketDeskFirstRunSetupPageTests.An_anonymous_visitor_is_not_signed_out` and the four of `FirstRunSetupViewModelTests`. The next run of the mutation check is to show them killing what the evidence names; every other survivor is classified there.

The second mutation run (2026-12-16, job 01M9Z4F2, `--parallel 1`, once, after DEV-41) scored 76.4% (killed 110, survived 30, no coverage 4), still below 80%: the item stays `in progress` (BR-4). Every survivor is classified in `mutation-P-024.md`. Aimed tests for the four observable survivors were added after it, written after the code and so never seen red (testing T-2), without a second full run, as the job asked: `CreateDatabaseHandlerTests.A_password_of_fewer_than_5_characters_is_refused_before_the_database_is_made` (the rule's boundary), `FirstRunSetupViewModelTests.A_refusal_beside_the_password_fails_the_page`, `FirstRunSetupViewModelTests.With_the_setup_on_the_page_loads` and `FirstRunSetupViewModelTests.A_state_the_api_cannot_give_fails_the_page`. Four kills would give 114 of 144, 79.2%: the rest are null guards (class ruling), log-only messages, a named instance or an unreachable API no in-process test has, so 80% needs the owner's acceptance of the classified survivors or a decision to leave the item below the threshold.

Owner ruling of 2026-12-16 (Central for the owner, decision on the report of job 01M9Z4F2, option A): survivors that change only a log message are accepted as a class; survivors the evidence shows no in-process test can create are accepted one by one; the score stays recorded as 76.4%. Applied in `mutation-P-024.md` § Owner ruling of 2026-12-16 (job 01M9ZAZ5). Accepted: 8 survivors that change only a log message, and 6 that no in-process test can create. 13 survivors fit neither reason and are listed there as open, so the mutation step is not met and P-024 stays `in progress` (BR-4). To close it: a second mutation run that shows the four aimed tests killing their mutants, plus tests or the owner's decision for the other nine.

Job 01M9ZB5X (2026-12-16) added aimed tests for the nine open survivors that a test can kill. They were written after the code, so they were never seen red (testing T-2): `CreateDatabaseHandlerTests.A_setup_that_is_off_or_a_ready_database_is_refused_with_its_title` (the two refusal titles), `SetUpAdministratorHandlerTests.An_existing_administrator_beside_another_role_is_not_given_the_role_twice_and_is_saved` (Any to All, and the save), `FirstRunSetupViewModelTests.An_api_that_cannot_be_reached_is_a_failed_state`, `TicketDeskFirstRunSetupPageTests.With_the_setup_off_home_replaces_the_setup_page_in_the_history`, `TicketDeskFirstRunSetupEmptyApiTests.The_demo_reset_at_start_is_read_from_its_setting` and `TicketDeskFirstRunSetupEmptyApiTests.A_database_name_with_a_bracket_and_a_quote_is_created`. Item gate green: Unit 503, Architecture 20, Integration 24. The third mutation run (`--parallel 1`, once) scored 86.8% (killed 125, survived 16, no coverage 3). Every survivor is classified under the owner's rulings except one: the quote's escape in the `IF DB_ID` guard of `SetupInfrastructure.cs:43`, which a test with the empty odd-named database made first would kill. That survivor is open, so P-024 stays `in progress` (BR-4).
Job 01M9ZERW (2026-12-16) added `TicketDeskFirstRunSetupEmptyApiTests.An_existing_empty_database_with_a_quote_and_a_bracket_is_found_and_brought_to_the_schema`: the empty database whose name holds a quote and a closing bracket is made first, then create-database finds it, skips `CREATE DATABASE` and brings it to the schema. Written after the code, so never seen red (testing T-2). Item gate green: Unit 503, Architecture 20, Integration 25. The fourth mutation run (`--parallel 1`, once) scored 86.1% (killed 124, survived 17, no coverage 3): the new test killed the quote escape of `SetupInfrastructure.cs:43`, but three mutants the third run had killed survived it with the same production code: `SetupDomain.cs:26` (an existing empty database read as ready), `SetupInfrastructure.cs:25` (the attached-file flag) and `GetDatabaseStateQuery.cs:34` (the Azure SQL service name). Each is a case a test can observe, so none fits the owner ruling of 2026-12-16; they are open in `mutation-P-024.md`, and P-024 stays `in progress` (BR-4). The job stopped there, as it was told to.
Job 01M9ZK1J (2026-12-16) added three aimed tests, written after the code and so never seen red (testing T-2): `GetDatabaseStateQueryTests.An_existing_database_without_tables_is_not_ready`, `GetDatabaseStateQueryTests.An_azure_sql_edition_names_the_database_as_the_azure_sql_service` and `TicketDeskFirstRunSetupEmptyApiTests.A_connection_that_attaches_a_file_names_the_file_as_the_database`. Item gate green: Unit 505, Architecture 20, Integration 26. The fifth mutation run (`--parallel 1`, once) scored 86.1% (killed 124, survived 17, no coverage 3): the three open survivors of the fourth run were killed; `SetupInfrastructure.cs:17`, `SetupInfrastructure.cs:32` and `DatabaseSeeding.cs:26` survived it, each killed by an earlier run on the same production code, and are recorded as run-to-run variation under the owner's rule of 2026-12-16 (Central, decision on the report of job 01M9ZERW). No survivor is open (`mutation-P-024.md`).

After DEV-41 and the aimed tests the item gate ran green (Unit 494, Architecture 20, Integration 21, before the aimed unit tests), and the feature gate ran green: Unit 499, Architecture 20, Integration 1082, the format check without a change; `node scripts/port.mjs check` green.

The first feature gate was red on 8 tests: the gate around the router rendered again on every navigation, so the sign-in page reached from a protected page showed the error page (seven `SignInParityTests` cases), and `TicketDeskNotFoundTests`, which renders the whole client, waited on the new state call to an API it had not faked. Both were repaired (the gate renders again only when its answer changes, and treats an API it cannot reach as a state it cannot read; the not-found test fakes the new API client like its others), the item gate ran again green (Unit 494, Architecture 20, Integration 19), and the feature gate then ran green: Unit 494, Architecture 20, Integration 1080, the format check without a change. The gate fix came after the mutation run, so the next run covers it.

## Flows

| # | Flow | Outcome |
|---|---|---|
| W-1 | From the empty-database Reset, open the home page, then `/tickets` | Both go to "First Run Setup": the database configuration and the Create Database form, no "ready" line |
| W-2 | On the setup page, submit the form empty | The browser refuses: each field is required |
| W-3 | Fill Email `owner@example.com`, Password, Display Name `Site Owner`, choose "Create Database" | The same page: "Your database is configured and ready to use!", the Setup Complete panel with its advice and "Go to TicketDesk"; no form |
| W-4 | Choose "Go to TicketDesk", then sign in as `owner@example.com` with the password given | The home page, not the setup; signed in as Site Owner, with the administrator menu |
| W-5 | From the empty-database Reset, fill the form with the password `abcd` (4 characters) and choose "Create Database" | The original: a server error page, and a database left without an administrator; the port (DEV-41): the same setup page with "Passwords must be at least 5 characters." above the form, no database made |
| W-6 | After W-3, open `/first-run-setup` again | Both: the database configuration with "ready", Setup Complete, no form (create-database itself refused on the port, DEV-20, which the page never offers) |

## Deviations

DEV-7, DEV-20, DEV-41

## Proof

- **Reference gate**: Verification green: reference gate (against the original; tests: FirstRunSetupParityTests).
- **Seen red on the port**: `FirstRunSetupParityTests.Every_page_goes_to_setup_until_create_database_makes_the_administrator` red because the page is missing: Expect(page).ToHaveURLAsync(expected) failed, Expected: "https://localhost:7070/first-run-setup", Received: "https://localhost:7070/"; `TicketDeskFirstRunSetupPageTests.A_page_goes_to_the_setup_page_while_the_database_is_not_ready` assertion failed: The assertion did not pass within the timeout period (navigation.Uri should be "http://localhost/first-run-setup"); `TicketDeskFirstRunSetupPageTests.An_empty_database_shows_its_state_and_the_create_database_form` assertion failed: The assertion did not pass within the timeout period (no panel headings); `TicketDeskFirstRunSetupEmptyApiTests.An_empty_database_is_not_ready_and_its_state_names_the_server_and_the_catalog` assertion failed: response.StatusCode should be HttpStatusCode.OK but was HttpStatusCode.Unauthorized; `TicketDeskFirstRunSetupEmptyApiTests.Create_database_makes_the_schema_the_administrator_and_their_settings` assertion failed: created.StatusCode should be HttpStatusCode.NoContent but was HttpStatusCode.Unauthorized; `TicketDeskFirstRunSetupPageTests.Create_database_posts_the_form_and_shows_setup_complete` assertion failed: The assertion did not pass within the timeout period (no #Email field); `TicketDeskFirstRunSetupApiTests.Create_database_is_refused_once_the_database_is_ready_and_the_user_is_kept` assertion failed: refused.StatusCode should be HttpStatusCode.Conflict but was HttpStatusCode.Unauthorized; `TicketDeskFirstRunSetupApiTests.With_setup_disabled_the_setup_is_refused` assertion failed: response.StatusCode should be HttpStatusCode.OK but was HttpStatusCode.Unauthorized; `TicketDeskFirstRunSetupClientTests.The_state_is_read_and_create_database_is_posted_on_their_routes` assertion failed: state.Value should be DatabaseStateDto { SetupEnabled = True, … } but was null; `TicketDeskFirstRunSetupEmptyApiTests.A_password_the_rules_refuse_is_refused_before_anything_is_made` assertion failed: refused.StatusCode should be HttpStatusCode.BadRequest but was HttpStatusCode.NoContent; `TicketDeskFirstRunSetupPageTests.A_refused_password_shows_the_rules_message_and_keeps_the_form` assertion failed: the view model threw InvalidOperationException "One or more validation errors occurred." in place of naming the refusal above the form; not seen red: DEV-7 keeps behaviour the port already has (`TicketDeskFirstRunSetupApiTests.Create_database_from_another_origin_is_refused`)
- **Item gate**: Verification green: roadmap item gate (integration tests: FirstRunSetupParityTests, TicketDeskFirstRunSetupEmptyApiTests, TicketDeskFirstRunSetupApiTests, TicketDeskFirstRunSetupPageTests, TicketDeskFirstRunSetupClientTests).
- **Mutation**: mutation: score 86.1% (killed 124, survived 17, no coverage 3, timeout 0)

## Review

- **Verdict**: PARITY, 2026-12-16, artifacts/P-024-parity-report.md (fresh parity reviewer pass, job 01M9ZVF3, started with the item id only; reference gate green, item gate green: Unit 505, Architecture 20, Integration 26; the tree unchanged outside `artifacts/` before and after it)
- **Walk-through**: 6 flows EQUIVALENT, 2026-12-16
- **Walk-through details** (job 01M9ZVF3): the reviewer walked W-1 to W-6 by hand in en-US on the original and then on the port, each from the empty-database first state; W-5 differs only as DEV-41 says; in W-4 the port's account menu reads "Site Owner" and its Settings menu offers Manage Users, Manage Projects, Application Settings, Push Notification Settings, Demo Data Management and Search Management, as the original showed in the extra look of job 01M9ZK1J. Before it, this job's own look on the port (fill, click, snapshot, from `node _tools/port.mjs reset --empty`) saw the same menu and display name. Out of the walk: the original's legacy-upgrade routes (no legacy database on the port's schema), and the sign-out of a signed-in visitor by the setup page, pinned on the port by `TicketDeskFirstRunSetupPageTests.A_signed_in_visitor_is_signed_out_by_the_setup_page`. The feature gate before the review ran green: Unit 505, Architecture 20, Integration 1087, the format check without a change
- **Earlier verdict**: PARITY (parity reviewer, 2026-12-16, job 01M9Z4F2; report `artifacts/P-024-parity-report.md`, not committed); reference gate green (FirstRunSetupParityTests), item gate green (Integration 21). That verdict was given while the mutation check was red (76.4%); the item is `ported` since job 01M9ZK1J, its mutation check met under the owner's rulings
- **Earlier walk-through**: the reviewer walked W-1 to W-6 by hand on the original and then on the port, each from the empty-database first state: equivalent; W-5 differs only as DEV-41 says (the original a server error, the port the rule's message above the form). Not inspected: the administrator menu and the display name after sign-in in W-4 (the account menu was hidden from the snapshot); the browser's locale could not be read, and the walked pages show no date or number
- **Extra look** (job 01M9ZK1J, 2026-12-16, by hand: fill, click, snapshot): on the original, from the empty-database Reset, create-database as `owner@example.com` / Site Owner, then sign in: the account menu reads "Site Owner", and the Settings menu offers Manage Users, Manage Projects, Application Settings, Push Notification Settings, Demo Data Management and Search Management. On the port: NOT WALKED. Blocking step: `node _tools/port.mjs start` refused because https://localhost:7028/ was already held by pid 68872, an API started from another checkout (`D:\source\Ports\Deskizr\deskizr`), which this job may not end. No difference was found, and no walk finding was recorded.
- **Earlier review decision** (superseded by the fresh verdict at the top of this section, after the feature gate of job 01M9ZVF3 ran green): no production file changed after the PARITY verdict above (`git diff 9ee3b5c HEAD` shows nothing outside tests and port artefacts), so that verdict and its walk-through cover the code as it is now. P-024 still stays `ported` (job 01M9ZK1J): the feature gate, which runs before the review (BR-31), was red (Unit 505, Architecture 20, Integration 778 passed and 309 failed, every failure a parity test on the port), because the port could not start while pid 68872 of another checkout held https://localhost:7028/. To finish: end that process, run the feature gate again green, then set `reviewed`

## Questions

- Q-1: The schema is run by create-database in the API, which needs the DbUp runner of `src/Migrations`; the architecture lists Application's only reference as Contracts. Recommended: Application references the Migrations project (a library by architecture BR-12) and its Infrastructure gateway calls `MigrationRunner.Run`, so EF Core still creates nothing. Alternative: a script outside the API creates the schema, and the port's setup page cannot create the database as the original's does. Work goes on with the recommended answer. **Answered** by Central for the owner, 2026-12-16 (decision 01M9Z4ED): (a) the application references the Migrations project and runs the existing scripts, as built.
- Q-2: The Setup Complete panel tells the reader to set `ticketdesk:SetupEnabled` to false in web.config or the Azure portal; on the port the setting is `TicketDesk:SetupEnabled` of the API. Recommended: keep the original's text, as the source has it (BR-1), and let the owner propose a Change deviation for the wording later. Work goes on with the recommended answer. **Answered** by Central for the owner, 2026-12-16 (decision 01M9Z4ED): (a) keep the original's text.
- Q-3: A password the original's password rules refuse makes its create-database fail with a server error after the schema is made (its `CreateAsync` result is not read, the role is added to a user that was not saved), leaving a ready database without an administrator. Recommended: a Change deviation, to be proposed by Central for the owner, by which the port refuses such a password with the password rule's message before anything is made; until then the port follows the original's code as far as it can and creates no parity test for it. Work goes on without a test for that case. **Answered** by Central for the owner, 2026-12-16 (decision 01M9Z4ED): (a) a new Change deviation, DEV-41, approved by Central for the owner on 2026-12-16; built test first (the two DEV-41 tests of Tests).
- Q-4: The Azure Info panel shows only on Azure (`WEBSITE_SITE_NAME`, an Azure SQL edition, Azure Search, Azure Storage); the port has no Azure Search and no Azure Storage connection. Recommended: the port shows the panel for the App Service's site name and an Azure SQL edition, and never names a search or storage service. Work goes on with the recommended answer. **Answered** by Central for the owner, 2026-12-16 (decision 01M9Z4ED): as built (App Service name and Azure SQL only).

## Cost

- **Start**: 2026-12-16 08:04
- **End**: 2026-12-16 10:53
- **Elapsed**: 2h 49m
- **Agent cost**: pending
- **Owner time**: pending

## Lessons for the pack

- A component placed around the router (here the first-run setup's gate) must not render again on every navigation: a render of the router in the middle of its own navigation broke the page it was showing (the sign-in parity tests showed the error page). Render it again only when its own answer changes.
- A bUnit test that renders the whole `App` needs every API client the components around the router call faked, or the test waits on a real connection to an address with nothing behind it.
- An item whose first state is no database needs its API to start without one: the start's seed has to wait for the setup before the empty-database tests can fail on an assertion rather than on the start's exception.
