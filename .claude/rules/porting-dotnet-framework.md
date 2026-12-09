---
paths:
  - "_port/**"
---
<!-- guideline: porting -->
# Porting a .NET Framework 4.x application to modern .NET

The stack guidance of the porting process (`.claude/rules/porting.md`) for an original on the .NET Framework 4.x and a target on the latest .NET. The process, its rules BR-1 to BR-13 and its artefacts are the porting rule's; this guideline only says what they mean for this stack. The skills of the porting pack find it by its first line, `<!-- guideline: porting -->`, not by its name. It loads for the files of the port folder (Pack value **Port folder**, default `_port/`).

## What the original needs to run

For the reference run (`run-reference`, BR-23 to BR-25), before the analysis: what a .NET Framework 4.x application needs to be built, to start and to be used, per kind of need, and how each is made available in the disposable copy in the Pack value **Reference run folder**. Read it in the original; build, install and run nothing there (BR-7). The scripts under `_port/reference/` hold no secret: a script reads a supplied thing from the place its need names (BR-24).

| Kind | What to look for | How it is made available |
|---|---|---|
| **Build** | The solution file and each `.csproj` (its `TargetFrameworkVersion`, its `ToolsVersion`, an old-style or SDK-style project); MSBuild and the .NET Framework targeting pack and developer pack of that version; `packages.config` and a `NuGet.config` with a private feed; an assembly reference with a `HintPath` into a `lib/` folder or outside the repository; a web application's `Microsoft.WebApplication.targets` import; a post-build step | Claude: a Build script that clones or exports the recorded commit into the copy, restores the packages (`nuget restore` for `packages.config`), and runs MSBuild from the Visual Studio Build Tools of the version the projects need. A private feed's credentials, or a library only the owner has, are the owner's: `waiting`, with the place outside the project and the original |
| **Data** | The `connectionStrings` in `web.config` and `app.config`; the `DbContext` and its code-first migrations, a database initializer and its seed, an `.mdf` in `App_Data`, SQL scripts, a `.sqlproj`; the engine and its version (SQL Server or another; a connection string to LocalDB or to an attached file, `AttachDBFilename`, is redirected, see the next column) | Claude: a Reset script that gives the original a named database of its own on the developer's local SQL Server (Machine), reached with Windows sign-in; an environment variable names another instance, and no credential is written anywhere. A connection string that names LocalDB or attaches a file (`AttachDBFilename`) is redirected: the Reset puts the disposable copy's configuration back to the recorded commit, writes into it a connection string to the named database on the local SQL Server, drops that database when it exists, and lets the original's own initializers or migrations create it on Start; the original is never changed. A connection string that names a full SQL Server already is left as it is but for the database name the Reset writes. When nothing of the original creates its schema on Start, the Reset creates it from the original's own schema (its migrations applied by `migrate.exe` from the copy's build output, or its SQL scripts). The data is seeded from the original's seed or from seeded test data. A script calls `sqlcmd` with `-E -C -b` (Windows sign-in, the local server's certificate trusted, a SQL error ends it non-zero); a check that reads data names its tables with three-part names (`[Db].dbo.Table`), never `USE`. A backup is the owner's, anonymised; a copy of production data only on the owner's recorded decision, never a production database itself (BR-24) |
| **Configuration** | Each `ConfigurationManager.AppSettings[...]` and `appSettings` key the code reads without a value in the repository; a `configSource` or `file` attribute that points to a file that is not committed; `web.config` transforms (`Web.Debug.config`, `Web.Release.config`); machine keys; environment variables the code reads | Claude: a configuration file with local values, written into the copy by the Build or Reset script (a transform, or a `configSource` file generated there). A value that is a secret (an API key, a password) is the owner's, read by the script from its place |
| **Licence** | `licenses.licx` files, a licence key in `appSettings` or in code, a commercial component's licence file (a grid, a reporting tool, a PDF library), a licensing call at start | The owner's: `waiting`, with the place outside the project and the original where the licence file or key is to stand; the script reads it from there. When the original starts without it (a trial banner, a watermark), say so in a question, with the recommended answer |
| **Machine** | A database server the data needs; IIS Express or IIS and the application's site and bindings (`applicationhost.config`, the `.csproj`'s `IISUrl`), an HTTPS certificate, the ASP.NET state service, MSMQ, a Windows service the code calls, a scheduled task, a COM component, a GAC assembly, registry keys the code reads | The database server is the developer's local SQL Server (`localhost` or `.`, the default instance), the owner's standing choice for every port, provided by the developer's machine and reached with Windows sign-in; an environment variable names another instance, and no credential is written anywhere. The original and the port each run in a named database of their own on it. LocalDB is never used: a connection string that names it is redirected to the local SQL Server (Data). Claude where it can be made on the machine without the owner: IIS Express started by the Start script on a local port, a local development certificate. What needs administrator rights or the owner's installer (a COM component, a service, a GAC install) is `waiting` for the owner, or a question |
| **External service** | Each `HttpClient`, `WebClient` or WCF client endpoint (`system.serviceModel/client`), SMTP settings (`system.net/mailSettings`), a payment or identity provider, a message queue, a file share; whether the application starts without it | A stand-in, `stubbed`: a local stub the Start script runs, or a setting that points the client at a local folder (mail to a pickup directory); or `left out` on the owner's answer. Never a live service, and never a production one (BR-24) |
| **Install step** | A setup project or an installer, a first-run wizard (creating the first administrator, a setup page), a `README` or deployment document with manual steps (an IIS application pool, folder permissions, a scheduled task to register) | Claude: each step a script can do, done by the Reset or Start script (the first administrator seeded, the folders created in the copy). A step only the owner can do (an installer only they have) is `waiting` |

The Smoke check is one HTTP request to the started site (its home page or a health page), made by a Node script, `node _port/reference/smoke.mjs`, with the `fetch` built into Node: it prints the status code and a line of the answer as its output and exits non-zero on anything else, the same in Git Bash, PowerShell and a job, with no command line network tool; for a console or service application, a command it answers. Stop ends the IIS Express process the Start script began.

## What to inventory

Read in the original, at the recorded commit, from the Pack value **Reference source**; build and run nothing there (BR-7). For each, the inventory row's source path is the file that shows it.

| Inventory section | In a .NET Framework 4.x application |
|---|---|
| Projects | The solution file and each `.csproj`: its target framework (`v4.x`), its output (web application, library, console, Windows service), its project references. An old-style `.csproj` lists every compiled file; a file on disk it does not list is not part of the build |
| Dependencies | `packages.config` per project (or `PackageReference` in a newer `.csproj`), and every assembly reference with a `HintPath` into a `lib/` or `packages/` folder; for each, its state on modern .NET: available, successor (the package that replaces it), or none |
| Entry points | `Global.asax` (`Application_Start`, the route, filter and bundle registrations), the OWIN `Startup` class (`[assembly: OwinStartup]`, `app.Use...`), MVC and Web API controllers with their routes and attribute routes, `.ashx` handlers, `.asmx` and WCF `.svc` services, console `Main`, Windows service `OnStart` |
| Data model | Entity Framework 6 (EF6): the `DbContext`, its `DbSet`s, the fluent mappings in `OnModelCreating`, the code-first migrations and their seed; or ADO.NET, stored procedures and `.edmx` models; the connection strings in `web.config` |
| Features | What a user or the system can do: per controller action and view, per job, per message handled |
| Cross-cutting | Authentication and authorization (Forms authentication, ASP.NET Identity 2 on OWIN, `[Authorize]` and its roles, a custom membership provider), the dependency injection container and its registrations, configuration (`web.config` and its transforms, `appSettings`, `ConfigurationManager`), bundling and minification (`BundleConfig`), background jobs (a timer in `Global.asax`, a scheduler library, a Windows service), logging, caching (`HttpRuntime.Cache`, `System.Runtime.Caching`), e-mail, localization (`.resx`), session state |

## Replace candidates

The usual Replace candidates on modern .NET. Each is still a proposal of `plan-roadmap` with its recommendation, decided by the owner (BR-2, BR-3); Replace is chosen over Redesign, and Redesign over Port, when the value is equal.

| In the original | Replace candidate on modern .NET |
|---|---|
| ASP.NET MVC 5 and Web API 2 | ASP.NET Core MVC and controllers (or Razor Pages, a Redesign) |
| OWIN middleware and `Global.asax` | The ASP.NET Core middleware pipeline and `Program.cs` |
| Entity Framework 6 | EF Core; the code-first migrations are not carried over: one new initial migration reproduces the schema the last EF6 migration left, and the parity tests read the same data |
| ASP.NET Identity 2 | ASP.NET Core Identity, keeping the existing user, role and password hash tables readable (its compatibility mode for the version 2 hash) |
| A third-party dependency injection container | The built-in dependency injection of modern .NET, unless a registration needs what it lacks |
| `web.config`, `appSettings`, `ConfigurationManager` | `appsettings.json` and `IConfiguration` with the options pattern |
| Bundling and minification (`System.Web.Optimization`) | Static files served as they are, or a build-time bundler |
| Background jobs in the web process | A hosted service (`BackgroundService`) |
| `HttpRuntime.Cache` | `IMemoryCache` |
| `System.Web` session, `HttpContext.Current` | ASP.NET Core session and `IHttpContextAccessor`, or a Redesign that passes the value |

A dependency with no successor is a question for the owner, with the recommended answer first (BR-8).

## The parity harness

The first roadmap item, P-000 (BR-10), makes both code bases run the same parity tests:

- The original runs as the reference run starts it: P-000 builds on the reference run's commands (`_port/reference-run.md`: Build, Reset, Start, Smoke check, Stop) from the disposable copy in the Pack value **Reference run folder**, and does not make the original run itself. The reference gate's commands call Reset and Start before the tests and Stop after them, so every run of the parity tests on the original starts from the same first data. Nothing is built in the original's folder.
- The port's data: the port's reset drops and creates the port's database on the same server as the original's (the local SQL Server, with Windows sign-in, `sqlcmd` with `-E -C -b`), then runs the DbUp migration runner (`src/Migrations`) on it; EF Core creates nothing.
- Reset is repeatable: the reference gate is run twice in a row, both green, once when P-000 sets the harness up and again whenever a reference script changes. A second red run is a fault of the reference scripts (a database, a file or a process the first run left behind), repaired before any item is `ported`.
- The target is the new solution on the latest .NET, under `src/`, with its own test projects.
- The parity tests live in the target's integration test project and reach both applications over HTTP, by the base address the run gives them: the reference gate points them at the original, the item gate at the port. A test that needs the database seeds or reads it through the same SQL on both. A test that cannot reach the original over HTTP (a library, a job) calls a small test host built for each side from the same test source.
- A target whose UI does not post forms cannot be driven by the same HTTP requests as the original's form posts: Blazor Server (its pages run over a SignalR connection, and a test cannot post a form to it), and Blazor WebAssembly (its pages run in the browser and call the port's API over HTTP, and those requests are not the original's form posts, so one request cannot be sent to both). Two means reach both applications then, and the choice between them is the owner's: `plan-roadmap` raises it as a question for the owner, and this guideline does not decide it. Plain HTTP for reads, redirects and JSON, on both applications as above. A headless browser driving the same steps on both applications, with one selector map per application (the original's page and the port's name their fields and buttons differently), where a step is a form the user fills in; in both, the state left behind is read the same way on both (the same SQL on the database, or the same read request).
- What runs the port is the commands P-000 records as the Verification Commands; the reference gate wraps the reference run's commands around the same tests. An env value of the reference gate (`verify.reference.env`) holds no secret; it names where the secret stands (a connection string with credentials or a licence key stays outside the target and the original, BR-24).
- For a web application P-000 also records how the port is started and where it answers, as the Project settings' **Human check** (for example `dotnet run --project src/<App>.Web` and its local URL), so both applications can be walked (BR-10, BR-28).
- P-000 writes the harness from the templates of this pack, installed under `.claude/templates/porting-dotnet/`, filling in their placeholders (the solution's namespace, the addresses, the original's port, the selectors, the first test's route and text): `ParityFixture.cs.txt` (the fixture: the application chosen by `PARITY_TARGET`, the original by the reference run's Reset and Start, the port by its run script's reset and start; Playwright's Chromium installed and launched headless; the default expect timeout 30 s; and the collection definition `ParityGroup`, never `…Collection`, which CA1711 refuses), `ParitySelectors.cs.txt` (one selector map per application), `FirstParityTests.cs.txt` (the first parity test, a page opened anonymously), `port-run.mjs.txt` (the port's run script, `_tools/port.mjs`: reset as above, start on the https launch profiles with pid files and logs under `artifacts/port-run/`, stop) and `verify-reference.json` (the `verify.reference` block, with `PARITY_TARGET` `original` in its env, and `verify.integration`). Start and Stop stand in the fixture, its Stop in its dispose, always, also after a red test, and not as commands of the gate: `verify.mjs` stops at the first red command, so a Stop placed after the tests in the gate would not run after a red test and would leave the application running.

## The walk-through

The parity reviewer walks every flow of an item's note on the original and then on the port, and compares what a user can do and learn, never the pixels (BR-28).

What a user sees in a browser in a .NET Framework 4.x web application, and so what a flow of the note covers:

- the views a controller action renders (Razor `.cshtml` views and their partials and layouts, Web Forms `.aspx` pages), with the data they show;
- the forms a user fills in and posts, their fields, and the anti-forgery token they carry;
- the client script that changes what is shown or sent (jQuery, unobtrusive validation and Ajax, a page's own script), and what an Ajax call returns into the page;
- the redirects that follow an action (`RedirectToAction`, a post-redirect-get, a login redirect from `[Authorize]`), and the page a user lands on;
- the validation messages: data annotations shown by `ValidationMessageFor` and the validation summary, `ModelState` errors added in code, and a `TempData` message shown after a redirect;
- the error pages (`customErrors`), and what is refused to whom (an action under `[Authorize(Roles = ...)]`).

A job, a Web API endpoint another system calls, or a library has no flow: its note's Flows holds the None line, and its parity tests at the entry point are its comparison.

How the two are started side by side for the walk-through, each on its own data in its first state:

- the original from its disposable copy in the Pack value **Reference run folder**, by the reference run's Reset and Start (`_port/reference-run.md`), on IIS Express at its local port; its Stop ends it afterwards;
- the port by the Project settings' **Human check**, on Kestrel at another local port, against its own database, reset to the same seeded first data the original's Reset gives;
- both answer at the same time, so every flow is walked on the original first and then on the port, with the Project settings' **Browser tool**; both are stopped afterwards.

## The testing rules for a roadmap item

The testing guideline of the `dotnet-shared` pack (first line `<!-- guideline: testing -->`) applies to a port with a roadmap item in place of a slice: T-1 to T-13 and R-1 to R-7 hold as written, read this way:

- The parity test is the item's slice test: an integration test through the real entry point, written first. Before the port's code exists it is seen green on the original (reference gate) and then red on the port (T-1: the failure names the missing behaviour); a test that stays red on the original is corrected, never the original (BR-5, BR-13).
- A parity test asserts the same on both code bases; a difference carries the id of an approved deviation (BR-5). T-3 and T-9 hold for both runs: no weakened assertion, no skipped test on either side.
- The item's record (T-11) is its port note: each behaviour with its parity test, both gate lines, the failure seen on the port, the mutation check's score line.
- The mutation check proves the item's tests can fail, on the lines the item changed under `src/`, with its evidence in the item's folder: `node scripts/mutation-check.mjs --slice <item id> --base <the item's base commit> --evidence _port/items/<item id>/`. Survivors are classified there as for a slice (T-4, T-13).
- The mutation proof of a browser-driven port (a target whose pages run in a browser, such as Blazor WebAssembly): client logic lives in view models and service delegates that pages only inject. The mutation check runs the in-process tests: the Unit tests (view models) and the in-process Integration tests (API tests, bUnit page tests), selected with `--test-project` or `--test-filter`. Parity tests driven in a browser out of process cannot kill a mutant and are not the mutation proof; client logic an item changes needs an in-process test of its own, seen red first beside the item's parity test.
