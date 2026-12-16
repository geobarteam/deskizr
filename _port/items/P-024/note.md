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

Written in step 3.

## Behaviour

| Behaviour | Source | Parity test |
|---|---|---|
| On an empty database (no database at all after the empty Reset) with setup enabled, every page of the application goes to `/first-run-setup` | `TicketDesk/TicketDesk.Web.Client/Infrastructure/DbSetupFilter.cs`, `TicketDesk/TicketDesk.Web.Client/App_Start/DatabaseConfig.cs:30-47` | `FirstRunSetupParityTests.Every_page_goes_to_the_setup_page_which_shows_the_database_state` |
| The setup page, without the layout: "TicketDesk - First-Run Setup"; Application Insights "Disabled"; Database Configuration (server type `LocalDb - <edition>`, as the original's check of `IsLocalDB` is true on any SQL Server, server name, database name, "SQL Catalog"); the Create Database form (Email, Password, Display Name) | `TicketDesk/TicketDesk.Web.Client/Views/FirstRunSetup/_DatabaseInfo.cshtml`, `TicketDesk/TicketDesk.Web.Client/Models/SystemInfoViewModel.cs` | `FirstRunSetupParityTests.Every_page_goes_to_the_setup_page_which_shows_the_database_state` |
| Create Database creates the database and its schema, the Default project and the settings, the four roles, the administrator in TdAdministrators, their e-mail notification destination, the push notification settings; the page then says the database is ready and shows Setup Complete with "Go to TicketDesk" | `TicketDesk/TicketDesk.Web.Client/Controllers/FirstRunSetupController.cs:168-240` | `FirstRunSetupParityTests.Create_database_creates_the_administrator_and_shows_setup_complete` |
| After it, the pages are no longer sent to setup and the administrator signs in with the password given | `TicketDesk/TicketDesk.Web.Client/Controllers/FirstRunSetupController.cs:179-183` | `FirstRunSetupParityTests.Create_database_creates_the_administrator_and_shows_setup_complete` |
| Once the database is ready, create-database is refused, an existing user name gets no new password and no role (DEV-20) | DEV-20 | port only, under DEV-20 |
| A state change from another origin is refused (DEV-7) | DEV-7 | port only |

## Tests

| Parity test | In-process twin | Behaviour |
|---|---|---|
| `FirstRunSetupParityTests.Every_page_goes_to_the_setup_page_which_shows_the_database_state` | `TicketDeskFirstRunSetupPageTests.A_page_goes_to_the_setup_page_while_the_database_is_not_ready` | Every page goes to the setup page on an empty database |
| `FirstRunSetupParityTests.Every_page_goes_to_the_setup_page_which_shows_the_database_state` | `TicketDeskFirstRunSetupPageTests.An_empty_database_shows_its_state_and_the_create_database_form` | The setup page, the database state and the form |
| `FirstRunSetupParityTests.Every_page_goes_to_the_setup_page_which_shows_the_database_state` | `TicketDeskFirstRunSetupEmptyApiTests.An_empty_database_is_not_ready_and_its_state_names_the_server_and_the_catalog` | The database state the API reads |
| `FirstRunSetupParityTests.Create_database_creates_the_administrator_and_shows_setup_complete` | `TicketDeskFirstRunSetupEmptyApiTests.Create_database_makes_the_schema_the_administrator_and_their_settings` | Create-database: schema, administrator, notification settings, search index, a JSON request (DEV-7) |
| `FirstRunSetupParityTests.Create_database_creates_the_administrator_and_shows_setup_complete` | `TicketDeskFirstRunSetupPageTests.Create_database_posts_the_form_and_shows_setup_complete` | The page after create-database |
| `FirstRunSetupParityTests.Create_database_creates_the_administrator_and_shows_setup_complete` | `TicketDeskFirstRunSetupApiTests.Create_database_is_refused_once_the_database_is_ready_and_the_user_is_kept` | Refused on a ready database, no takeover of an existing user name, DEV-20 |
| `FirstRunSetupParityTests.Create_database_creates_the_administrator_and_shows_setup_complete` | `TicketDeskFirstRunSetupApiTests.Create_database_from_another_origin_is_refused` | The origin check, DEV-7 |
| `FirstRunSetupParityTests.Create_database_creates_the_administrator_and_shows_setup_complete` | `TicketDeskFirstRunSetupApiTests.With_setup_disabled_the_setup_is_refused` | Setup disabled: refused, as the original's `WhenSetupEnabled` sends it home |
| `FirstRunSetupParityTests.Create_database_creates_the_administrator_and_shows_setup_complete` | `TicketDeskFirstRunSetupClientTests.The_state_is_read_and_create_database_is_posted_on_their_routes` | The client's routes, DEV-7 |

## Flows

| # | Flow | Outcome |
|---|---|---|
| W-1 | From the empty-database Reset, open the home page, then `/tickets` | Both go to "First Run Setup": the database configuration and the Create Database form, no "ready" line |
| W-2 | On the setup page, submit the form empty | The browser refuses: each field is required |
| W-3 | Fill Email `owner@example.com`, Password, Display Name `Site Owner`, choose "Create Database" | The same page: "Your database is configured and ready to use!", the Setup Complete panel with its advice and "Go to TicketDesk"; no form |
| W-4 | Choose "Go to TicketDesk", then sign in as `owner@example.com` with the password given | The home page, not the setup; signed in as Site Owner, with the administrator menu |

## Deviations

DEV-7, DEV-20

## Proof

- **Reference gate**: pending
- **Seen red on the port**: pending
- **Item gate**: pending
- **Mutation**: pending

## Review

- **Verdict**: pending
- **Walk-through**: pending

## Questions

- Q-1: The schema is run by create-database in the API, which needs the DbUp runner of `src/Migrations`; the architecture lists Application's only reference as Contracts. Recommended: Application references the Migrations project (a library by architecture BR-12) and its Infrastructure gateway calls `MigrationRunner.Run`, so EF Core still creates nothing. Alternative: a script outside the API creates the schema, and the port's setup page cannot create the database as the original's does. Work goes on with the recommended answer.
- Q-2: The Setup Complete panel tells the reader to set `ticketdesk:SetupEnabled` to false in web.config or the Azure portal; on the port the setting is `TicketDesk:SetupEnabled` of the API. Recommended: keep the original's text, as the source has it (BR-1), and let the owner propose a Change deviation for the wording later. Work goes on with the recommended answer.
- Q-3: A password the original's password rules refuse makes its create-database fail with a server error after the schema is made (its `CreateAsync` result is not read, the role is added to a user that was not saved), leaving a ready database without an administrator. Recommended: a Change deviation, to be proposed by Central for the owner, by which the port refuses such a password with the password rule's message before anything is made; until then the port follows the original's code as far as it can and creates no parity test for it. Work goes on without a test for that case.
- Q-4: The Azure Info panel shows only on Azure (`WEBSITE_SITE_NAME`, an Azure SQL edition, Azure Search, Azure Storage); the port has no Azure Search and no Azure Storage connection. Recommended: the port shows the panel for the App Service's site name and an Azure SQL edition, and never names a search or storage service. Work goes on with the recommended answer.

## Cost

- **Start**: 2026-12-16 08:04
- **End**: pending
- **Elapsed**: pending
- **Agent cost**: pending
- **Owner time**: pending

## Lessons for the pack

none yet
