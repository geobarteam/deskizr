# Reference run: TicketDesk 2.5

What the original needs to be built, to start and to be used, read from its code at the recorded commit, and how it is made to run from its disposable copy. Every need has an id and a source path, in backticks, relative to the original's folder. Ids never change once written. No secret is written here: a need says that something is needed and where it stands, never its content.

## Reference

- **Path**: `D:/source/Ports/Deskizr/ticketdesk`
- **Commit**: `110dfedb3a819ea056d466181575a7fc55f9b9a9`
- **Reference run folder**: `D:/source/Ports/Deskizr/ticketdesk-run`
- **Date read**: 2026-12-06

## Needs

Kind is Build, Data, Configuration, Licence, Machine, External service or Install step. Supplied by is Claude or owner. For the owner, Where is the place where the supplied thing stands: an absolute path in backticks, outside this project and outside the original. For Claude, Where says what makes it available. State is provided, stubbed (a stand-in takes its place), waiting, or left out (with the id of the answered question that says so in Where).

| # | Need | Kind | Source | Supplied by | Where | State |
|---|---|---|---|---|---|---|
| N-1 | The source at the recorded commit in a disposable copy outside the original and the project | Build | `TicketDesk/TicketDesk-2.5.sln` | Claude | `_port/reference/build.mjs` clones the original (read only) into the Reference run folder and detaches at the commit; not made yet: the job that read the needs may write only inside the project (Q-1) | waiting |
| N-2 | MSBuild with the web application targets (old-style projects, ToolsVersion 12.0, `Microsoft.WebApplication.targets` import) | Build | `TicketDesk/TicketDesk.Web.Client/TicketDesk.Web.Client.csproj` | Claude | On this machine: Visual Studio Enterprise 2022 17.14 MSBuild with `WebApplications/Microsoft.WebApplication.targets` (v17.0), found by vswhere in `_port/reference/env.mjs` | provided |
| N-3 | .NET Framework 4.6.2 reference assemblies (12 projects target v4.6.2, 2 target v4.5.2); this machine has v4.5.2, v4.7.2 and v4.8 but no v4.6.2 | Build | `TicketDesk/TicketDesk.Web.Client/TicketDesk.Web.Client.csproj` | Claude | `_port/reference/build.mjs` restores the NuGet package Microsoft.NETFramework.ReferenceAssemblies.net462 and passes `TargetFrameworkRootPath` to MSBuild; nothing installed on the machine (Q-2); not run yet (Q-1) | waiting |
| N-4 | The NuGet packages of every `packages.config` (64 in the web project, among them the prerelease Microsoft.ApplicationInsights.JavaScript 0.22.9-build00167), from nuget.org; no `NuGet.config`, no private feed, no `HintPath` outside `packages/` | Build | `TicketDesk/TicketDesk.Web.Client/packages.config` | Claude | `_port/reference/build.mjs`: `MSBuild -t:restore -p:RestorePackagesConfig=true` into the copy's `TicketDesk/packages/`; not run yet: needs nuget.org, which this job may not reach (Q-1) | waiting |
| N-5 | SQL Server LocalDB, instance `MSSQLLocalDB` (the README names LocalDB 2014 or 2016) | Machine | `TicketDesk/TicketDesk.Web.Client/Web.config` | Claude | On this machine: `MSSQLLocalDB` at version 17.0.1000.7 (SQL Server 2025 LocalDB), with `sqllocaldb` and `sqlcmd` on the path | provided |
| N-6 | The database `App_Data/TicketDesk.mdf` attached by file name (`AttachDBFilename=\|DataDirectory\|TicketDesk.mdf`); schema created by the EF6 code-first migrations of the domain, identity and push notification contexts when the first-run setup runs | Data | `TicketDesk/TicketDesk.Web.Client/App_Start/DatabaseConfig.cs` | Claude | `_port/reference/reset.mjs` drops the LocalDB database whose files lie in the copy's `App_Data` and empties that folder: first state, the empty database (Q-3 for the parity tests' first data); not run yet (Q-1) | waiting |
| N-7 | The Lucene search index and the attachment filestore under `App_Data` (Azure Search and Azure Blob storage are used only when the `AzureSearch` or `AzureStorage` connection strings exist; the original's `Web.config` has neither) | Data | `TicketDesk/TicketDesk.IO/FileStorage/TicketDeskFileStorage.cs` | Claude | `_port/reference/reset.mjs` empties the copy's `App_Data`; the original recreates both on use; not run yet (Q-1) | waiting |
| N-8 | A web server for the ASP.NET MVC 5 application: IIS Express (the csproj names `https://localhost:44373/` and port 52771) | Machine | `TicketDesk/TicketDesk.Web.Client/TicketDesk.Web.Client.csproj` | Claude | On this machine: `C:/Program Files/IIS Express/iisexpress.exe`; `_port/reference/start.mjs` starts it in `/path` mode on `http://localhost:52771/` (Q-4) | provided |
| N-9 | The `ticketdesk:*` appSettings (SetupEnabled true, DemoModeEnabled false, ResetDemoDataOnStartup false, RegisterEnabled false, HomeEnabled true): all with a value in the original's `Web.config`, no `configSource`, no machine key, no environment variable needed outside Azure (`WEBSITE_SITE_NAME`) | Configuration | `TicketDesk/TicketDesk.Web.Client/Web.config` | Claude | The copy's `Web.config` as committed; nothing to write | provided |
| N-10 | Application Insights stays off: without the appSetting `ticketdesk:InsightsInstrumentationKey` (commented out in `Web.config`) the startup disables telemetry, so the key in `ApplicationInsights.config` is never used to send | Configuration | `TicketDesk/TicketDesk.Web.Client/App_Start/Startup.Insights.cs` | Claude | The original's own configuration; the scripts add no key | provided |
| N-11 | The first-run setup wizard: on an empty database every request redirects to `/first-run-setup`, whose `create-database` post runs the migrations and creates the first administrator from the e-mail and password typed in | Install step | `TicketDesk/TicketDesk.Web.Client/Controllers/FirstRunSetupController.cs` | Claude | The smoke check stops at the wizard's page; which first data the parity tests use, and how the first administrator is made without a password in the project, is Q-3 | waiting |
| N-12 | SMTP for e-mail notifications (default server `localhost`, port 25, set in the database); push notifications are off in the first data (`IsEnabled = false`), so nothing is sent while they stay off | External service | `TicketDesk/TicketDesk.PushNotifications/Delivery/SmtpDeliveryProviderConfiguration.cs` | Claude | Not needed by the smoke check; a local SMTP sink on `localhost:25` when an item tests e-mail (Q-5) | waiting |

## Commands

Each is run from the project's root. A command that cannot be given yet is written as: not established yet.

- **Build**: not established yet
- **Reset**: not established yet
- **Start**: not established yet
- **Smoke check**: not established yet
- **Stop**: not established yet

The scripts are written and pass `node --check`, but none has run (Q-1): `node _port/reference/build.mjs`, `node _port/reference/reset.mjs`, `node _port/reference/start.mjs`, `node _port/reference/smoke.mjs`, `node _port/reference/stop.mjs`. Each becomes its command once it has run.

## Proof

The smoke check's last output line and its date, written only after it ran; until then: not established yet.

- **Smoke check**: not established yet

## Questions

A question is decided when it has an answer. The recommended answer comes first.

| Id | Question | Recommended answer | Answer | Date |
|---|---|---|---|---|
| Q-1 | The job that read the needs (01M95JV3R993WPDS4GZ3GY9G63) may write only inside this project and may not start a network program, so it could not make the copy in the Reference run folder or restore the packages from nuget.org. How do the scripts get run? | Run `run-reference` again in an attended session in this project, or in a job allowed to write to `D:/source/Ports/Deskizr/ticketdesk-run` and to reach nuget.org; it runs Build, Reset, Start, Smoke check and Stop and records them | | |
| Q-2 | The .NET Framework 4.6.2 Developer Pack is not installed on this machine. Where do the 4.6.2 reference assemblies come from? | From the NuGet package Microsoft.NETFramework.ReferenceAssemblies.net462 (1.0.3), passed to MSBuild as `TargetFrameworkRootPath` by the Build script: nothing installed on the machine and nothing changed in the original. Alternative: the owner installs the 4.6.2 Developer Pack | | |
| Q-3 | Which first data does the reference run reset to for the parity tests? | The empty database (the first-run setup) for the smoke check; for the parity tests, the original's own demo data, by writing `ticketdesk:DemoModeEnabled=true` into the copy's `Web.config` in the Reset script (demo users and tickets from the original's seed, no password written by us). Alternative: the first-run setup posted by the Reset script with an administrator whose generated password stays in the Reference run folder, never in the project | | |
| Q-4 | The csproj runs the site at `https://localhost:44373/` (IIS Express with its development certificate). May the reference run use plain HTTP on `http://localhost:52771/`? | Yes: no code requires HTTPS (no `RequireHttps`, no secure cookie setting), `/path` mode needs no `applicationhost.config` and no certificate. Revisit when a parity test touches cookies or redirects to HTTPS | | |
| Q-5 | E-mail notifications send to an SMTP server (default `localhost:25`). Is SMTP part of the reference run? | Left out of the reference run while push notifications stay off in the first data; the item that ports notifications (a risk area) adds a local SMTP sink on `localhost:25` as a stand-in. Never a live mail server | | |

## Cost

- **Start**: 2026-12-06 12:48
- **End**: 2026-12-06 12:52
- **Elapsed**: 0h 04m
- **Agent cost**: pending
- **Owner time**: pending
