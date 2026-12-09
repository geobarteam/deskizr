# Reference run: TicketDesk 2.5

What the original needs to be built, to start and to be used, read from its code at the recorded commit, and how it is made to run from its disposable copy. Every need has an id and a source path, in backticks, relative to the original's folder. Ids never change once written. No secret is written here: a need says that something is needed and where it stands, never its content.

## Reference

- **Path**: `D:/source/Ports/Deskizr/ticketdesk`
- **Commit**: `110dfedb3a819ea056d466181575a7fc55f9b9a9`
- **Reference run folder**: `D:/source/Ports/Deskizr/ticketdesk-run`
- **Date read**: 2026-12-06
- **Parity data**: the original's demo data (the owner's answer to Q-3), seeded by the original's own demo seed: `node _port/reference/reset.mjs --demo` writes `ticketdesk:SetupEnabled=false` and `ticketdesk:DemoModeEnabled=true` into the copy's `Web.config` (the owner's answer to roadmap Q-4), starts the original on the empty database (domain migrations and demo tickets), stops and starts it again (only then are the Identity and push notification initializers set, `TicketDesk/TicketDesk.Web.Client/App_Start/Startup.Database.cs:30-34`), signs in as a user that does not exist (the first use of the Identity context runs its migrations and the demo users' seed) and stops it; 37 tickets and the demo users `admin@example.com`, `staff@example.com`, `user@example.com`

## Needs

Kind is Build, Data, Configuration, Licence, Machine, External service or Install step. Supplied by is Claude or owner. For the owner, Where is the place where the supplied thing stands: an absolute path in backticks, outside this project and outside the original. For Claude, Where says what makes it available. State is provided, stubbed (a stand-in takes its place), scripted (its script exists under `_port/reference/`, named in backticks in Where, and has not run yet), waiting, or left out (with the id of the answered question that says so in Where). A need the original itself leaves switched off (a telemetry key it ships empty) is provided, supplied by Claude, with Where beginning: off in the original.

| # | Need | Kind | Source | Supplied by | Where | State |
|---|---|---|---|---|---|---|
| N-1 | The source at the recorded commit in a disposable copy outside the original and the project | Build | `TicketDesk/TicketDesk-2.5.sln` | Claude | `_port/reference/build.mjs` clones the original (read only) into the Reference run folder and detaches at the commit (made 2026-12-06, Q-1) | provided |
| N-2 | MSBuild with the web application targets (old-style projects, ToolsVersion 12.0, `Microsoft.WebApplication.targets` import) | Build | `TicketDesk/TicketDesk.Web.Client/TicketDesk.Web.Client.csproj` | Claude | On this machine: the MSBuild of Visual Studio Enterprise 18 (`C:/Program Files/Microsoft Visual Studio/18/Enterprise/MSBuild/Current/Bin/MSBuild.exe`) with the web application targets, found by vswhere in `_port/reference/env.mjs` | provided |
| N-3 | .NET Framework 4.6.2 reference assemblies (12 projects target v4.6.2, 2 target v4.5.2); this machine has v4.5.2, v4.7.2 and v4.8 but no v4.6.2 | Build | `TicketDesk/TicketDesk.Web.Client/TicketDesk.Web.Client.csproj` | Claude | On the owner's answer to Q-2, `_port/reference/build.mjs` compiles every project against the .NET Framework 4.8 reference assemblies installed on this machine (`-p:TargetFrameworkVersion=v4.8`); no file of the copy changes, nothing installed | provided |
| N-4 | The NuGet packages of every `packages.config` (64 in the web project, among them the prerelease Microsoft.ApplicationInsights.JavaScript 0.22.9-build00167), from nuget.org; no `NuGet.config`, no private feed, no `HintPath` outside `packages/` | Build | `TicketDesk/TicketDesk.Web.Client/packages.config` | Claude | `_port/reference/build.mjs`: `MSBuild -t:restore -p:RestorePackagesConfig=true` on the web project with `SolutionDir` set, into the copy's `TicketDesk/packages/` (restore warns of known vulnerabilities in old packages, NU1901 to NU1904; the reference run is local only) | provided |
| N-5 | SQL Server LocalDB, instance `MSSQLLocalDB` (the README names LocalDB 2014 or 2016) | Machine | `TicketDesk/TicketDesk.Web.Client/Web.config` | Claude | On this machine: `MSSQLLocalDB` at version 17.0.1000.7 (SQL Server 2025 LocalDB), with `sqllocaldb` and `sqlcmd` on the path | provided |
| N-6 | The database `App_Data/TicketDesk.mdf` attached by file name (`AttachDBFilename=\|DataDirectory\|TicketDesk.mdf`); schema created by the EF6 code-first migrations of the domain, identity and push notification contexts when the first-run setup runs | Data | `TicketDesk/TicketDesk.Web.Client/App_Start/DatabaseConfig.cs` | Claude | `_port/reference/reset.mjs` drops the LocalDB database whose files lie in the copy's `App_Data` and empties that folder: first state, the empty database; with `--demo`, the original's demo data for the parity tests (Q-3, roadmap Q-4), seeded by the original itself as Parity data says | provided |
| N-7 | The Lucene search index and the attachment filestore under `App_Data` (Azure Search and Azure Blob storage are used only when the `AzureSearch` or `AzureStorage` connection strings exist; the original's `Web.config` has neither) | Data | `TicketDesk/TicketDesk.IO/FileStorage/TicketDeskFileStorage.cs` | Claude | `_port/reference/reset.mjs` empties the copy's `App_Data`; the original recreates both on use | provided |
| N-8 | A web server for the ASP.NET MVC 5 application: IIS Express (the csproj names `https://localhost:44373/` and port 52771) | Machine | `TicketDesk/TicketDesk.Web.Client/TicketDesk.Web.Client.csproj` | Claude | On this machine: `C:/Program Files/IIS Express/iisexpress.exe`; `_port/reference/start.mjs` starts it in `/path` mode on `http://localhost:52771/` (Q-4) | provided |
| N-9 | The `ticketdesk:*` appSettings (SetupEnabled true, DemoModeEnabled false, ResetDemoDataOnStartup false, RegisterEnabled false, HomeEnabled true): all with a value in the original's `Web.config`, no `configSource`, no machine key, no environment variable needed outside Azure (`WEBSITE_SITE_NAME`) | Configuration | `TicketDesk/TicketDesk.Web.Client/Web.config` | Claude | The copy's `Web.config` as committed; nothing to write | provided |
| N-10 | Application Insights stays off: without the appSetting `ticketdesk:InsightsInstrumentationKey` (commented out in `Web.config`) the startup disables telemetry, so the key in `ApplicationInsights.config` is never used to send | Configuration | `TicketDesk/TicketDesk.Web.Client/App_Start/Startup.Insights.cs` | Claude | off in the original: its own configuration; the scripts add no key | provided |
| N-11 | The first-run setup wizard: on an empty database every request redirects to `/first-run-setup`, whose `create-database` post runs the migrations and creates the first administrator from the e-mail and password typed in | Install step | `TicketDesk/TicketDesk.Web.Client/Controllers/FirstRunSetupController.cs` | Claude | The empty database after Reset shows the wizard, where the smoke check stops; the parity tests use the original's demo data instead of the wizard (Q-3), so no administrator password is written anywhere | provided |
| N-12 | SMTP for e-mail notifications (default server `localhost`, port 25, set in the database); push notifications are off in the first data (`IsEnabled = false`), so nothing is sent while they stay off | External service | `TicketDesk/TicketDesk.PushNotifications/Delivery/SmtpDeliveryProviderConfiguration.cs` | Claude | Left out of the reference run (Q-5); the item that ports notifications adds a local SMTP sink on `localhost:25` as a stand-in | left out |
| N-13 | The solution `TicketDesk-2.5.sln` cannot be loaded at the recorded commit: `TicketDesk.PushNotifications.Job.csproj` is not well-formed XML (line 67, a `<Reference>` for WindowsAzure.Storage 8.5.0 without its end tag, left by a merge), so MSBuild stops with MSB4025. That project is an Azure WebJob listed only in `Properties/webjobs-list.json` for publishing; the web application has no reference to it | Build | `TicketDesk/TicketDesk.PushNotifications.Job/TicketDesk.PushNotifications.Job.csproj` | Claude | `_port/reference/build.mjs` builds `TicketDesk.Web.Client.csproj` and its project references, not the solution; the original is not changed. The WebJob is not built and does not run in the reference run | provided |

## Commands

Each is run from the project's root, and stands here only once it ran. A command that cannot be given yet is written as: not established yet.

- **Build**: `node _port/reference/build.mjs`
- **Reset**: `node _port/reference/reset.mjs`
- **Start**: `node _port/reference/start.mjs`
- **Smoke check**: `node _port/reference/smoke.mjs`
- **Stop**: `node _port/reference/stop.mjs`

All five ran on 2026-12-06, in this order. Reset stops a running original first. Start waits until `http://localhost:52771/` answers (it answered 302). Stop ends the IIS Express process; afterwards the port no longer answers. For the parity tests' data, Reset takes `--demo` (`node _port/reference/reset.mjs --demo`, the sequence Parity data describes) and the smoke check takes `--demo` too (`node _port/reference/smoke.mjs --demo`), which also reads the seeded records from the copy's database; without it, Reset gives the empty database of the smoke check. On 2026-12-09 Reset `--demo`, Start and Smoke check `--demo` ran, then Reset, Start, Smoke check and Stop again on the empty database (still the first-run setup); Reset puts the copy's `Web.config` back to the recorded commit before it writes the two demo settings, so the copy has no change left after a plain Reset.

## Proof

The smoke check's last output line and its date, written only after it ran; until then: not established yet. When Parity data names a data set, the smoke check, run after Reset and Start, also reads something only the seeded data shows (a record the seed writes and an empty database lacks), and that line stands under Seeded data with its date; until then: not established yet, and the reference run is not green.

- **Smoke check**: smoke: ok 200 /first-run-setup "First Run Setup", 2026-12-06
- **Seeded data**: seeded: ok 37 tickets, "Test Unassigned Ticket" 1, admin@example.com 1, 2026-12-09

## Questions

A question is decided when it has an answer. The recommended answer comes first.

| Id | Question | Recommended answer | Answer | Date |
|---|---|---|---|---|
| Q-1 | The job that read the needs (01M95JV3R993WPDS4GZ3GY9G63) may write only inside this project and may not start a network program, so it could not make the copy in the Reference run folder or restore the packages from nuget.org. How do the scripts get run? | Run `run-reference` again in an attended session in this project, or in a job allowed to write to `D:/source/Ports/Deskizr/ticketdesk-run` and to reach nuget.org; it runs Build, Reset, Start, Smoke check and Stop and records them | Attended, in this session: `run-reference` runs Build, Reset, Start, Smoke check and Stop and records them | 2026-12-06 |
| Q-2 | The .NET Framework 4.6.2 Developer Pack is not installed on this machine. Where do the 4.6.2 reference assemblies come from? | From the NuGet package Microsoft.NETFramework.ReferenceAssemblies.net462 (1.0.3), passed to MSBuild as `TargetFrameworkRootPath` by the Build script: nothing installed on the machine and nothing changed in the original. Alternative: the owner installs the 4.6.2 Developer Pack | Compile against .NET Framework 4.8 (`-p:TargetFrameworkVersion=v4.8` on the MSBuild command line), not the 4.6.2 reference assemblies; the original runs on the installed 4.8 runtime either way. The owner accepts that the compatibility behaviours keyed on the target framework may differ from a 4.6.2 build | 2026-12-06 |
| Q-3 | Which first data does the reference run reset to for the parity tests? | The empty database (the first-run setup) for the smoke check; for the parity tests, the original's own demo data, by writing `ticketdesk:DemoModeEnabled=true` into the copy's `Web.config` in the Reset script (demo users and tickets from the original's seed, no password written by us). Alternative: the first-run setup posted by the Reset script with an administrator whose generated password stays in the Reference run folder, never in the project | The recommended answer: the empty database for the smoke check; the original's demo data (`ticketdesk:DemoModeEnabled=true` written into the copy's `Web.config` by Reset) for the parity tests | 2026-12-06 |
| Q-4 | The csproj runs the site at `https://localhost:44373/` (IIS Express with its development certificate). May the reference run use plain HTTP on `http://localhost:52771/`? | Yes: no code requires HTTPS (no `RequireHttps`, no secure cookie setting), `/path` mode needs no `applicationhost.config` and no certificate. Revisit when a parity test touches cookies or redirects to HTTPS | Yes: plain HTTP on `http://localhost:52771/` | 2026-12-06 |
| Q-5 | E-mail notifications send to an SMTP server (default `localhost:25`). Is SMTP part of the reference run? | Left out of the reference run while push notifications stay off in the first data; the item that ports notifications (a risk area) adds a local SMTP sink on `localhost:25` as a stand-in. Never a live mail server | Left out of the reference run while push notifications stay off; a local SMTP sink comes with the notifications item | 2026-12-06 |

## Cost

- **Start**: 2026-12-06 12:48
- **End**: 2026-12-09 08:56
- **Elapsed**: 0h 12m
- **Agent cost**: pending
- **Owner time**: pending

Elapsed is the working time of two sessions, not End minus Start: the reading, 12:48 to 12:52 (4 min), and the run after the owner's answers, 20:20 to 20:22 (2 min), recorded as 6 min; the demo-data Reset after the owner's answer to roadmap Q-4, 2026-12-09 08:50 to 08:56 (6 min).
