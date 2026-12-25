# Port note: P-003 Database schema, data access and demo data

## Item

- **Id**: P-003
- **Name**: Database schema, data access and demo data: the domain, identity and notification tables as the last EF6 migrations leave them, the JSON setting columns, the settings created on first read, the domain context's save events, the Default project, the demo seed in demo mode and the demo reset at start
- **Class**: Replace

## Source paths

Here and in Target paths a code span that looks like a path (it holds a / or ends in a file extension, such as Web.config, with its lines if any) is checked as one: it exists, and so do its lines; any other code span is not read as a path.

`TicketDesk/TicketDesk.Domain/Migrations/` (the 23 domain migrations, InitialCreate to Td2.5.022), `TicketDesk/TicketDesk.Domain/Migrations/Configuration.cs:23-44` (context key, the seed: the Default project on a database without one, the demo data in demo mode)

`TicketDesk/TicketDesk.Domain/Migrations/DemoDataManager.cs:24-119` (remove all data, the demo project and the 37 demo tickets)

`TicketDesk/TicketDesk.Domain/TdDomainContext.cs:99-130` (the JSON columns, the notification's foreign key without cascade), `TicketDesk/TicketDesk.Domain/TdDomainContext.cs:161-189` (the settings created on first read), `TicketDesk/TicketDesk.Domain/TdDomainContext.cs:225-392` (the save pipeline and its static events, see Q-1)

`TicketDesk/TicketDesk.Domain/Model/TicketEvent.cs:77-94` (the create event), `TicketDesk/TicketDesk.Domain/Localization/TicketTextUtility.cs:30-49` (its description), `TicketDesk/TicketDesk.Domain/Model/TicketStatus.cs`, `TicketDesk/TicketDesk.Domain/Model/TicketActivity.cs`

`TicketDesk/TicketDesk.Web.Identity/Migrations/Configuration.cs:22-65` (automatic migrations, the identity seed at every start), `TicketDesk/TicketDesk.Web.Identity/Migrations/DemoIdentityDataManager.cs:52-101` (the demo users), `TicketDesk/TicketDesk.Web.Identity/TicketDeskRoleManager.cs:69-166` (the four roles, their names and descriptions)

`TicketDesk/TicketDesk.PushNotifications/Migrations/Configuration.cs:22-40` (automatic migrations; the notification tables appear at the first use of the context), `TicketDesk/TicketDesk.PushNotifications/Migrations/DemoPushNotificationDataManager.cs` (see Q-3)

`TicketDesk/TicketDesk.Web.Client/App_Start/Startup.Database.cs:24-37`, `TicketDesk/TicketDesk.Web.Client/App_Start/DatabaseConfig.cs:30-77`, `TicketDesk/TicketDesk.Web.Client/App_Start/DatabaseConfig.cs:121-129` (the start: the migrations and their seed, ResetDemoDataOnStartup)

The original as it runs, on 2026-12-10: its database after the reference run's Reset with demo data and its Start (schema, keys, indexes and foreign keys read from `INFORMATION_SCHEMA` and `sys`), started again on that database (the demo tickets are not seeded again: the seed runs only when the start applies migrations), and once signed in as the demo administrator and on the push notification settings page, which made its push notification context create the `notifications` tables (read the same way).

## Target paths

`src/Migrations/Scripts/2026121001_TicketDeskSchema.sql` (every table of the schemas `dbo` and `notifications`, each created only when missing)

`src/Application/Tickets/Domain/` (TicketsDomain.cs until it was split one type per file, 2026-12-17), `src/Application/Tickets/Handlers/SeedTicketData/SeedTicketDataHandler.cs`, `src/Application/Tickets/Infrastructure/` (TicketsInfrastructure.cs until it was split one type per file, 2026-12-17), `src/Contracts/Tickets/` (TicketsContracts.cs until it was split one type per file, 2026-12-17)

`src/Application/Users/Domain/` (UsersDomain.cs until it was split one type per file, 2026-12-17), `src/Application/Users/Handlers/SeedUsers/SeedUsersHandler.cs`, `src/Application/Users/Infrastructure/` (UsersInfrastructure.cs until it was split one type per file, 2026-12-17), `src/Contracts/Users/` (UsersContracts.cs until it was split one type per file, 2026-12-17)

`src/Host/TicketDesk/Api/Hosting/DatabaseSeeding.cs`, `src/Host/TicketDesk/Api/Program.cs`, `src/Application/Deskizr.Application.csproj`, `Directory.Packages.props` (Microsoft.Extensions.Identity.Core 10.0.16, Microsoft.Bcl.Cryptography 10.0.16 pinned over the vulnerable 10.0.15 it brings)

`_tools/port.mjs` (`start --demo`: the API in demo mode), `src/Test/Integration/Parity/ParityFixture.cs` (the database of the application under test; the port started with `--demo`)

`src/Application/Shared/Domain/` (SharedDomain.cs until it was split one type per file, 2026-12-17) (`Outcome.OrThrow`: a seed that fails ends the start)

`src/Test/Integration/Parity/DatabaseParityTests.cs`; in process: `src/Test/Integration/Tickets/TicketDeskDatabaseSeedTests.cs`, `src/Test/Integration/Notifications/NotificationsSchemaTests.cs`, `src/Test/Unit/Shared/OutcomeTests.cs`

## Behaviour

Each observable behaviour of the source, with the parity test that pins it.

| Behaviour | Source | Parity test |
|---|---|---|
| The `dbo` tables and their columns, in order, with types, lengths, nullability, identities and defaults, as the last migrations leave them (`__MigrationHistory` is EF6's and not carried over, DEV-5; `SchemaVersions` is the port's DbUp journal) | `TicketDesk/TicketDesk.Domain/Migrations/`, `TicketDesk/TicketDesk.Web.Identity/Migrations/Configuration.cs:22-29` | `DatabaseParityTests.The_tables_and_columns_are_those_the_last_migrations_leave` |
| Their primary keys, indexes and foreign keys under the original's names, with the original's delete rules (no cascade from a subscriber to its notifications) | `TicketDesk/TicketDesk.Domain/Migrations/`, `TicketDesk/TicketDesk.Domain/TdDomainContext.cs:102-105` | `DatabaseParityTests.The_keys_indexes_and_foreign_keys_are_those_the_last_migrations_leave` |
| The `notifications` tables, columns, keys and indexes: the original creates them at the first use of its push notification context, the port with the schema (DEV-5) | `TicketDesk/TicketDesk.PushNotifications/Migrations/Configuration.cs:22-40` | none (DEV-5: the original has no such table before a user signs in); in-process: `NotificationsSchemaTests.The_notification_tables_are_those_the_original_s_automatic_migrations_leave` (trait `Deviation` DEV-5), its expected lines read from the original after that first use |
| A new database gets the Default project; in demo mode also the NullSoft project | `TicketDesk/TicketDesk.Domain/Migrations/Configuration.cs:34-41`, `TicketDesk/TicketDesk.Domain/Migrations/DemoDataManager.cs:43` | `DatabaseParityTests.A_new_database_gets_the_Default_project_and_the_demo_project`; in-process: `TicketDeskDatabaseSeedTests.Without_demo_mode_a_new_database_gets_the_Default_project_and_the_four_roles_only` |
| The 37 demo tickets in the Default project, in order: their type, category, creator and owner, assignee, status (Test Ticket L closed), the staff user as status setter and last updater, priority, tags, details, a day older each, last updated two hours after their status date, created by the database's clock; each with one event "created the ticket" by its creator (activity Create) and its two tags; no subscriber, notification or user setting | `TicketDesk/TicketDesk.Domain/Migrations/DemoDataManager.cs:45-118`, `TicketDesk/TicketDesk.Domain/Model/TicketEvent.cs:77-94` | `DatabaseParityTests.A_demo_ticket_is_seeded_as_the_original_seeds_it` (37 rows), `DatabaseParityTests.The_demo_data_holds_37_tickets_and_no_subscriber_notification_or_user_setting`; in-process: `TicketDeskDemoSeedTests.In_demo_mode_the_first_start_seeds_the_demo_data_and_a_later_start_sets_up_only_the_staff_and_regular_users_again` |
| The dates are the server's local time, with its offset | `TicketDesk/TicketDesk.Domain/Migrations/DemoDataManager.cs:54`, `TicketDesk/TicketDesk.Domain/Migrations/DemoDataManager.cs:92` | `DatabaseParityTests.A_demo_ticket_is_seeded_as_the_original_seeds_it`; in-process: `TicketDeskDemoSeedTests` (the offset of each date) |
| The application settings of the demo data are the defaults, serialized as the original serializes them | `TicketDesk/TicketDesk.Domain/Migrations/DemoDataManager.cs:33`, `TicketDesk/TicketDesk.Domain/TdDomainContext.cs:107-127` | `DatabaseParityTests.The_application_settings_are_the_defaults`; in-process: `TicketDeskDemoSeedTests` |
| The four roles, with their display names, descriptions and discriminator, at every start | `TicketDesk/TicketDesk.Web.Identity/Migrations/Configuration.cs:54-65`, `TicketDesk/TicketDesk.Web.Identity/TicketDeskRoleManager.cs:69-166` | `DatabaseParityTests.The_four_roles_exist_with_their_names_and_descriptions`; in-process: `TicketDeskDatabaseSeedTests` |
| In demo mode the three demo users, each in its role, with the demo password, a new security stamp, lockout enabled, nothing confirmed | `TicketDesk/TicketDesk.Web.Identity/Migrations/DemoIdentityDataManager.cs:52-101` | `DatabaseParityTests.The_three_demo_users_exist_in_their_roles`, `DatabaseParityTests.A_demo_user_has_the_demo_password_and_a_security_stamp` (three rows); in-process: `TicketDeskDemoSeedTests` |
| A later start on a ready database seeds no domain data again; in demo mode it sets up the staff and regular users again and leaves the administrator alone while a user has its user name | `TicketDesk/TicketDesk.Web.Client/App_Start/DatabaseConfig.cs:47-75`, `TicketDesk/TicketDesk.Web.Identity/Migrations/DemoIdentityDataManager.cs:71-100` | none: a parity test cannot start an application twice; in-process: `TicketDeskDemoSeedTests.In_demo_mode_the_first_start_seeds_the_demo_data_and_a_later_start_sets_up_only_the_staff_and_regular_users_again` |
| With ResetDemoDataOnStartup a start removes all data but the Default project (tickets, events, tags, subscribers, notifications, user settings, other projects, the settings) and seeds the demo data again; ids go on | `TicketDesk/TicketDesk.Web.Client/App_Start/DatabaseConfig.cs:60-63`, `TicketDesk/TicketDesk.Web.Client/App_Start/DatabaseConfig.cs:121-129`, `TicketDesk/TicketDesk.Domain/Migrations/DemoDataManager.cs:24-42` | none: the reference run's Reset does not set the original's setting; in-process: `TicketDeskDemoResetTests.With_ResetDemoDataOnStartup_a_start_removes_all_data_but_the_Default_project_and_seeds_the_demo_data_again` |

Not carried in this item, each with its question: the save pipeline of the domain context and its static events (Q-1), the settings created on their first read (Q-2), the demo push notification data (Q-3). The port maps with EF Core only the tables its seed writes; the other tables are mapped by the items that first read or write them.

How the port differs inside, with nothing to observe: the schema is one DbUp script (the architecture's BR-12) in place of an EF Core initial migration, which DEV-5 names; the port seeds when the database holds no project, where the original seeds when its start applies migrations, which is a new database (the start on a ready database was observed not to seed again); the demo users are set up at the API's start, where the original's identity seed runs at the first use of its identity context after a start; a demo user found is reset in its row, where the original deletes it and creates it again (its claims and logins, tables no code of either uses, are not touched); the port writes ASP.NET Core Identity's current password hash where the original writes the Identity 2 one (Q-4).

## Flows

- **None**: the schema and the seed show nothing in a browser until the pages that read them (the ticket center, the sign-in); the parity tests read the database of each application with the same SQL, at the entry point, after each application's own Reset and Start.

## Deviations

DEV-5 (approved): EF Core on .NET 10 in place of EF6, the schema created for a new database by the port's migration scripts; the EF6 history table is not carried over. Pinned port only by `NotificationsSchemaTests.The_notification_tables_are_those_the_original_s_automatic_migrations_leave` (trait `Deviation` DEV-5); the `dbo` parity tests leave `__MigrationHistory` and `SchemaVersions` out on both.

DEV-42 (approved, 2026-12-18, by Central for the owner): the original's migration inserts the TicketDesk settings row when it creates `dbo.ApplicationSettings`; the port's migration script inserts none, the settings being created with their defaults on first read (Q-2). No code change. Recorded 2026-12-19 (review flag 11); DEV-5's wording now names the DbUp script `src/Migrations/Scripts/2026121001_TicketDeskSchema.sql`.

## Proof

- **Reference gate**: Verification green: reference gate (against the original; tests: DatabaseParityTests).
- **Seen red on the port**: Microsoft.Data.SqlClient.SqlException : Invalid object name 'Tickets'.
- **Item gate**: Verification green: roadmap item gate (integration tests: DatabaseParityTests, TicketDeskDatabaseSeedTests, TicketDeskDemoSeedTests, TicketDeskDemoResetTests, NotificationsSchemaTests).
- **Mutation**: mutation: score 98.1% (killed 203, survived 4, no coverage 0, timeout 2)

The reference gate ran once, 2026-12-10 12:09-12:09 (20 s), 47 of 47 green on its first run; no reference script changed for this item (the perf/fast-gates scripts it ran on were proven by two reference gates in a row before it). Seen red: all 47 parity tests on the port before its code, on the missing table. The in-process tests (`TicketDeskDatabaseSeedTests`, `TicketDeskDemoSeedTests`, `TicketDeskDemoResetTests`, `NotificationsSchemaTests`) were written after the code and green on their first run, not seen red (T-2): the mutation check shows they can fail. The item gate ran twice: red first on the architecture test `BR4_The_time_comes_from_the_clock_never_from_the_system_clock_directly` (a doc comment named the original's local clock), then green, 12:19:47-12:20:04 (17 s); after the mutation repairs twice more, green, 12:27:30-12:27:49 (19 s) and 12:34:47-12:35:05 (18 s).

The mutation check ran three times from base `a2140e5` (the head of `perf/fast-gates`), with the Unit and Integration projects and, by the check's new default, without the Parity tests; its three production projects ran in parallel lanes. First, 12:20:16-12:26:13 (5 min 57 s): "mutation: score 90.6% (killed 189, survived 16, no coverage 4, timeout 4)", red on four mutants without coverage: the start-up's failure branch (no seed fails) and the handler's guard for a database without a project. Repairs: the failure branch became `Outcome.OrThrow` in Shared/Domain with `OutcomeTests` (two unit tests, seen red on a `NotImplementedException` placed on purpose: "should throw System.InvalidOperationException but threw System.NotImplementedException"); the repository's first project is read with `FirstAsync`, which fails as the original's `First()` does; the demo titles became a local of the method, so their mutants can be activated; `TicketDeskDemoSeedTests` also reads all 37 titles in order. Second, 12:27:52-12:34:18 (6 min 26 s): "mutation: score 95.7% (killed 189, survived 9, no coverage 0, timeout 11)", green; one survivor showed the two seeds sharing one unit of work (the users' save also wrote the tickets the domain seed left pending), so each seed now runs in its own scope. Third, 12:35:09-12:41:01 (5 min 52 s): the Proof line above; its four survivors are classified in `mutation-P-003.md`: two mappings that EF Core's per-process model cache keeps out of reach of an in-process test (accepted), a key that repeats EF Core's convention and an argument guard (equivalent).

Feature gate, once, 12:41:22-12:43:02 (1 min 40 s): "Verification green: feature gate (every Verification Command, every integration test).", the format check and the parity tests of P-000 to P-002 on the port, started with `--demo`, included. A clean build after the package change (Microsoft.Extensions.Identity.Core, Microsoft.Bcl.Cryptography), 12:43:07-12:43:16: 0 warnings, 0 errors.

## Review

- **Verdict**: PARITY, 2026-12-10, artifacts/P-003-parity-report.md

First review, 2026-12-10 12:43-12:45 (job on `port/P-003-database`): the reviewer was started in the foreground with the item id only; it ran the reference gate and the item gate (the original and the port were started during the review), found no weak test, and accepted the None line of Flows after reading the original's start-up. Its report calls its own reading "reduced" (the note, `DatabaseParityTests` and `SeedTicketDataHandler` against `DemoDataManager.cs`): the identity seed and the schema script were not read line by line. The working tree was unchanged by the review.

## Questions

A bare `Q-3` is this note's own question or the roadmap's; a question of another artefact is named with that artefact before its id, `inventory Q-12` or `reference run Q-5`, never put in backticks.

- **Q-1**: The domain context's save pipeline (a new ticket's owner, creator, status and dates, its tags and create event; a changed ticket's last update, status date and tags; the subscribers; an event notification per subscriber; a deleted project's user settings; the static events after a save) runs only with a signed-in user's security provider, so nothing of it is seen before sign-in (P-004), and its outcome is what the ticket actions save. Where is it ported? Recommended: with the items whose actions save through it, each with its parity tests: P-011 (a new ticket), P-012 and P-013 (a changed ticket and its events), P-014 (subscribers and event notifications), P-018 (a deleted project); P-003 keeps the schema and the seed. **Answer** (the owner, through Central, 2026-12-10): the recommended answer; the save pipeline is ported with P-011 to P-014 and P-018, each with its parity tests.
- **Q-2**: The application settings are created with their defaults on their first read when the table holds none. No page or call of the port reads them yet. Recommended: with the first item that reads them (P-011, the new ticket's lists; P-019, the settings page), with a parity test on a database without the row; the demo data writes the row already (pinned). **Answer** (the owner, through Central, 2026-12-10): the recommended answer; the settings are created on first read with the first item that reads them.
- **Q-3**: The demo push notification data (each demo user's notification setting and e-mail destination, the application's notification settings) is created by the original's push notification seed at the first use of that context, which needs a signed-in user. Recommended: with P-021 and P-023, the items that use that context. **Answer** (the owner, through Central, 2026-12-10): the recommended answer; with P-021 and P-023.
- **Q-4**: The demo users' password hash: the original writes ASP.NET Identity 2's format, the port ASP.NET Core Identity's current one; both verify the demo password (pinned on both). Recommended: keep the current format; whether the sign-in also reads Identity 2 hashes of an existing database is roadmap Q-1 and DEV-6, P-004's. **Answer** (the owner, through Central, 2026-12-10): the recommended answer; the demo users keep ASP.NET Core Identity's hash format, and reading Identity 2 hashes stays with roadmap Q-1 and DEV-6.
- The latest EF Core needs .NET 11: roadmap Q-8, answered 2026-12-10: stay on .NET 10 with the latest 10.0.x patches.

## Cost

- **Start**: 2026-12-10 12:03
- **End**: 2026-12-10 12:47
- **Elapsed**: 0h 44m
- **Agent cost**: pending
- **Owner time**: pending

## Lessons for the pack

- **This item was built on the branch `perf/fast-gates`, not on `main`**: `port/P-003-database` was made from `perf/fast-gates` (the faster reference build and reset, the port's reset backup and the parallel mutation check, not merged yet), so its pull request carries those commits too, and it is merged after them. What the kit should change: nothing; the job asked for it.
- **The original's demo seed runs only when its start applies migrations.** Started again on its ready demo database it did not seed again (dates and password hashes unchanged), which makes a backup of the seeded database a faithful Reset; the backup is stamped with the day, since the demo dates follow the clock at seeding.
- **Tables an EF6 context creates lazily.** The original creates its push notification tables at the first use of that context, so its demo database has none, and a schema parity test after Reset and Start cannot show them. Reading them once from the original after a sign-in gave the expected lines of a port-only test under the deviation. What the kit should change: `porting-dotnet-framework.md` § What to inventory could say that a context with automatic migrations or a lazy initializer creates its tables at its first use, so the inventory names when.
- **A seed copied from the original saves in steps.** The original's demo seed saves, removes and saves again; the handler follows it (three saves), against the architecture's "saves once" (BR-6), which no test enforces. What the kit should change: the architecture could name a seed run at the start as an exception, or a startup task outside the handlers.
- **Stryker's parallel lanes and stateful integration tests.** The seed tests change their database between two starts of the API; each lane names its databases (`TEST_DATABASE_LANE`), so lanes do not share one.
