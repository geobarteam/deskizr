# Port note: P-000 Parity harness and application host

## Item

- **Id**: P-000
- **Name**: Parity harness and application host
- **Class**: Replace

## Source paths

`TicketDesk/TicketDesk.Web.Client/Controllers/HomeController.cs:54-58`

`TicketDesk/TicketDesk.Web.Client/Views/Home/About.cshtml:15-26`

`TicketDesk/TicketDesk.Localization/Views/Home/About.resx`

`TicketDesk/TicketDesk.Web.Client/App_Start/Startup.Filters.cs:21-25`

What P-000 carries over is the harness and the host. The OWIN start-up, MVC routing, SimpleInjector, the Web.config settings and the bundles (EP-1, EP-2, X-5, X-6, X-17) are replaced by the ASP.NET Core pipeline of the API and the Blazor WebAssembly client (DEV-1, DEV-27). Each later item ports the behaviour that runs through them. The one behaviour ported here is the about page's heading: anonymous (no Authorize attribute on the action, no global authorization filter), route about, heading About.Header.

## Target paths

`Deskizr.slnx`, `Directory.Build.props`, `Directory.Packages.props`, `global.json`, `.editorconfig`, `.gitignore`, `_docs/`, `_specs/`, `_tools/README.md`: the solution as scaffold-solution started it (commit 52eeb2e: solution Deskizr, subsystem TicketDesk with a client, without sign-in and without the sample slice)

`src/`: the projects Contracts, Application, Migrations, the API `src/Host/TicketDesk/Api/`, the client `src/Host/TicketDesk/Client/` and the three test projects

`src/Host/TicketDesk/Client/Home/Pages/AboutPage.razor`: the about page's heading

`src/Host/TicketDesk/Client/wwwroot/appsettings.json`, `src/Host/TicketDesk/Client/wwwroot/appsettings.Development.json`: the local API's address, https://localhost:7028/ (development runs on https, the owner's choice of 2026-12-09)

`src/Host/TicketDesk/Api/appsettings.Development.json`: the local client's origin, http://localhost:5178, among the allowed origins

`src/Test/Integration/Parity/ParityFixture.cs`, `src/Test/Integration/Parity/ParitySelectors.cs`, `src/Test/Integration/Parity/AboutParityTests.cs`: the harness and the first parity test

`_tools/port.mjs`: the port's reset, start and stop (the Human check, and the port's side of the parity tests)

`.claude/spec-driven.json`: the Verification Commands, the integration filter and the reference gate

`CLAUDE.md`: the Project settings P-000 establishes

## Behaviour

| Behaviour | Source | Parity test |
|---|---|---|
| `/about` opened anonymously shows the heading "About TicketDesk 2.5" | `TicketDesk/TicketDesk.Web.Client/Views/Home/About.cshtml:22-25` | `AboutParityTests.About_opened_anonymously_shows_the_about_heading` |

## Flows

| # | Flow | Outcome |
|---|---|---|
| W-1 | An anonymous visitor (no cookie) opens `/about` | The page shows the heading "About TicketDesk 2.5"; nothing is stored |

The rest of the about page (the title, the description, the shared layout and its menu) is P-001's and is not part of W-1.

## Deviations

none (the item's class rests on DEV-1, and its pages on DEV-27; its parity test asserts the same on both)

## Proof

- **Reference gate**: Verification green: reference gate (against the original; tests: AboutParityTests).
- **Seen red on the port**: `Microsoft.Playwright.PlaywrightAssertionException : Locator expected to have text` / `Error: element(s) not found 'About TicketDesk 2.5'` (`Locator("main article header h2")`, timeout 30000 ms; the port's client answered with its Not Found page)
- **Item gate**: Verification green: roadmap item gate (integration tests: AboutParityTests).
- **Mutation**: mutation: no production file or line changed since the base; nothing to mutate

The mutation check's base is `52eeb2e`, the scaffold's commit. P-000's own production changes are a markup-only Razor page and JSON settings, so nothing can be mutated. The scaffold's code has its own unit, architecture and integration tests, all green. Roadmap Q-6 asks how later items prove their client code. The feature gate ran green too, 2026-12-09 09:56, with the format check.

## Review

- **Verdict**: PARITY, 2026-12-09, artifacts/P-000-parity-report.md
- **Walk-through**: 1 flows EQUIVALENT, 2026-12-09

The earlier review answered DIFFERENCES (1), 2026-12-09: the reference gate failed on every second run in a row. Build's `git clean` empties the copy's App_Data while LocalDB still knows the database, so Reset's `ALTER DATABASE` failed with Msg 5120. Repaired in `_port/reference/reset.mjs`: a database whose files are gone is dropped without the `ALTER`. The reference gate then ran green twice in a row, and the item gate and the mutation check ran again with the same lines as above. The second review answered PARITY.

## Questions

A bare `Q-3` is this note's own question or the roadmap's; a question of another artefact is named with that artefact before its id, `inventory Q-12` or `reference run Q-5`, never put in backticks.

Q-6 (the roadmap's): how the mutation check proves an item's client code.

## Cost

- **Start**: 2026-12-09 09:43
- **End**: 2026-12-09 10:23
- **Elapsed**: 0h 40m
- **Agent cost**: pending
- **Owner time**: pending

## Lessons for the pack

- **The owner's standing choice for every port: the local SQL Server, never LocalDB** (reference run Q-6, 2026-12-09). The original and the port both run on the developer's local SQL Server (`localhost`, Windows sign-in), each in a named database of its own (here `TicketDeskReference` and `Deskizr`). The port's schema comes only from its DbUp migrations (architecture BR-12). What the kit should say:
  - `porting-dotnet-framework`, What the original needs to run, the Data and Machine rows: when the original's connection string names LocalDB or attaches a file (`AttachDBFilename=|DataDirectory|...`), Reset writes a connection string to a named database on the local SQL Server into the copy's `Web.config`, and drops that database. The original's own initializers or migrations create it on Start. The original is never changed.
  - `run-reference`: record the server as a Machine need, the local SQL Server with Windows sign-in, overridable by an environment variable (here `REFERENCE_SQLSERVER`). No credential is written anywhere.
  - The parity harness (P-000): the port's reset script (`_tools/port.mjs reset`) drops and creates the port's database on the same server and runs the DbUp migration runner (`src/Migrations`). EF Core creates nothing.
  - Why it matters beyond preference: with LocalDB and a file database in the copy, Build's `git clean -fdx` removed the database files while LocalDB still knew the database. Every second reference gate then failed with Msg 5120. That was the parity reviewer's DIFFERENCES (1). On a server the database lives outside the copy, so the copy can be cleaned without breaking it.
  - The SQL tools: `sqlcmd` (the go version) encrypts by default, so the scripts pass `-C` to trust the local server's certificate. A check that reads the database uses three-part names, not `USE`, because `USE` prints a line that breaks the parsing of the output.
- `architecture-blazor-wasm-azure` names the client's API address `DownstreamApi:BaseUrl`, but the dotnet-scaffold templates (`ClientRegistration.cs.txt`, the page tests) read `Api:BaseAddress`. One of the two should give way. P-000 keeps the scaffold's key.
- `scripts/scaffold.mjs` wrote a client `appsettings.Development.json` pointing at `https://localhost:5001`, and an API `AllowedOrigins` of `https://localhost:7070`. Neither matches the two `http` launch profiles it creates (API 5037, client 5178), and there is no `wwwroot/appsettings.json`. It should write the local ports of the launch profiles.
- Stryker.NET cannot compile a Blazor WebAssembly client project (`CS8805`, "Program using top-level statements must be an executable", in its mutated `Program.cs`). Parity tests that drive the port in a browser out of process never load a mutant in any case. The porting pack's mutation step should say how a WebAssembly client's code is proved (roadmap Q-6).
- `scripts/port.mjs` accepted no Mutation proof line for an item that changed no mutable line. `scripts/mutation-check.mjs` prints "mutation: no production file or line changed since the base; nothing to mutate" and exits 0. Patched in this project, on the owner's go of 2026-12-09, to accept that line; the pack should do the same.
- The reference run's Reset must survive its own Build: `git clean -fdx` removes a LocalDB database's files while the instance still knows it. The porting guideline's Data row could say that Reset drops such a database without opening it.
- `scripts/scaffold.mjs` should also write `.vscode/launch.json` and `.vscode/tasks.json`, so the owner can run and debug the application from the editor without writing them by hand (the owner's request, 2026-12-09). What Deskizr needed: a `build` task over the solution; a `reset database` task (`node _tools/port.mjs reset`, after `build`); an `API` configuration (`coreclr`, the API's built dll, `ASPNETCORE_URLS` the API's `https` launch profile addresses); a client configuration in two parts: a background task that runs `dotnet run --launch-profile https` for the client and waits for "Now listening on: https://...", and an `msedge` launch on the client's https address with an `inspectUri` that reaches the Blazor debug proxy over the client's http listener (`ws://localhost:<http port>/_framework/debug/ws-proxy?browser={browserInspectUri}`): the debugger runs on Node, which does not trust the development certificate, so with the profile's `wss://` `inspectUri` Edge stayed on about:blank, with that task as `preLaunchTask` and a `postDebugTask` that ends it. Two launch types failed on the owner's machine: the older `blazorwasm` type ("Could not find any debuggable target"), and C# Dev Kit 11.12.6's `dotnet` type, which starts the client's WebAssembly dll as a program (no `hostpolicy.dll`, nothing listens) instead of `blazor-devserver`); and a compound of both whose single `preLaunchTask` builds once, with a hidden API configuration without a build, so the two launches do not build the same projects at the same time. The addresses must be the launch profiles' (https 7028 and 7070 here, http 5037 and 5178 beside them), as for the `appsettings` of the point above. Development runs on https, the owner's choice: the client's `Api:BaseAddress` must then be the API's https address, and `port.mjs start` uses the `https` profiles, probing readiness on the http listeners because Node's `fetch` does not trust the development certificate.
- The reference gate stops at its first red command, so the original's Stop is called from the test fixture's dispose, not as a gate command. Otherwise a red parity test would leave IIS Express running.
