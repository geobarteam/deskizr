# Deskizr

Deskizr is the port of TicketDesk 2.5, an issue tracking system for IT help desks (ASP.NET MVC 5 on the .NET Framework 4.6.2), to Blazor WebAssembly on an Azure Static Web App, with its ASP.NET Core API on an Azure App Service, on .NET 10. The original lives read-only next to this project.

## Project settings

The development workflow is in `.claude/rules/spec-driven.md` (kit level 3 since 2026-12-30, its skills started by hand). The skills and agents read the values below.

The porting process leads within the port folder `_port/` and a reopened roadmap item, as `.claude/rules/porting.md` says; everything else, a new feature started with `/new-feature` included, follows the spec-driven workflow.

- **Reference feature**: none yet: the solution was started without the sample slice (`--no-sample`) and without sign-in (`--no-auth`); P-007, the first item that crosses every layer, becomes the reference once it is built
- **Risk areas** (a human go before code): authentication and identity, personal data, database schema (`src/Migrations/`), email and notifications
- **Specs folder**: `_specs/`
- **Protected branches** (never build on them): `main`
- **Working branch**: `dev`, created from the up-to-date main line when it does not exist; Claude commits, merges and pushes there without a pull request; `dev` reaches the main line (`main`) only through a pull request, and releases are made from the main line
- **Spec branch**: optional, `feature/<short-title>` from `dev`, with a title, never only a job id; merged into `dev` by Claude, without a pull request
- **Commit format**: `<type>(<scope>): <desc>`
- **Guidelines**: testing, porting, architecture, design
- **Models** (recommended since kit 3.27.2): `build-slice` and `port-item` on Opus 5.5 at low effort, as the kit recommends for building (the owner confirmed it on 2026-12-11; kit 2.6.5 had recommended `build-slice` on Sonnet 5.5); spec writing (`investigate`, `write-spec`, `amend-spec`) and review (`spec-critic`, `spec-reviewer`, the final review) stay on the stronger model, Opus 5.5

### Test levels

- **Outer test**: for a slice of a spec, the integration test below that its row in the spec names; for a reopened roadmap item, the parity tests, `src/Test/Integration/Parity/`: a headless browser (Playwright for .NET, Chromium) drives the same page on the original and on the port through one `ParityFixture`, which resets and starts the application named by `PARITY_TARGET` (`original` for the reference gate, the port otherwise) and stops it afterwards; one selector map per application (`ParitySelectors`, roadmap Q-3)
- **Integration test**: `src/Test/Integration/`: the parity tests above for what both applications show; for an endpoint or data access the API through its real entry point and container (`ApiFixture`) on a real SQL Server brought to the current schema by the migration runner; for a page the client's page rendered with bUnit on the client's real registrations, only the API clients, the clock and the browser faked (architecture BR-13)
- **Integration test location**: `src/Test/Integration/Parity/` for the parity tests, `src/Test/Integration/DesignSystem/` for the design and browser tests of Deskizr alone, `src/Test/Integration/<Module>/` for the others
- **End-to-end browser test** (optional): the parity tests are browser tests; beyond them, for the spec DesignSystem, the design and browser tests of Deskizr alone, `src/Test/Integration/DesignSystem/`: `DesignPagesTests` opens every page of `_docs/design-system/pages.json` in light and dark at 1440 and 390 pixels, scans it for WCAG 2.2 A and AA and photographs it under `artifacts/design/`; the browser tests there each check one behaviour that has no counterpart in the original. They run on Deskizr only, in the parity tests' shared collection, so it is started once for all of them
- **UI test**: bUnit, in `src/Test/Integration/`, for what the parity tests cannot observe
- **Unit test**: `src/Test/Unit/` (xUnit, Shouldly, NSubstitute); the architecture tests in `src/Test/Architecture/`
- **Human check**: after `dotnet build`, `node _tools/port.mjs reset` (the local database `Deskizr` at the current schema) and `node _tools/port.mjs start` (with `--demo`, `node _tools/port.mjs start --demo`, for the demo users to exist on the port): the client answers at `https://localhost:7070/`, the API at `https://localhost:7028/` (`/health`), each also on http (`5178`, `5037`); `node _tools/port.mjs stop` ends both. The original beside it: `node _port/reference/reset.mjs --demo`, `node _port/reference/start.mjs` (`http://localhost:44771/`), `node _port/reference/stop.mjs`
- **Browser tool**: the MCP server `playwright` of `.mcp.json`; its tools `mcp__playwright__*`; a job that runs `port-item` allows them one by one: `mcp__playwright__browser_click`, `mcp__playwright__browser_close`, `mcp__playwright__browser_console_messages`, `mcp__playwright__browser_drag`, `mcp__playwright__browser_drop`, `mcp__playwright__browser_emulate_media`, `mcp__playwright__browser_evaluate`, `mcp__playwright__browser_file_upload`, `mcp__playwright__browser_fill_form`, `mcp__playwright__browser_find`, `mcp__playwright__browser_handle_dialog`, `mcp__playwright__browser_hover`, `mcp__playwright__browser_navigate`, `mcp__playwright__browser_navigate_back`, `mcp__playwright__browser_network_request`, `mcp__playwright__browser_network_requests`, `mcp__playwright__browser_press_key`, `mcp__playwright__browser_resize`, `mcp__playwright__browser_select_option`, `mcp__playwright__browser_snapshot`, `mcp__playwright__browser_tabs`, `mcp__playwright__browser_take_screenshot`, `mcp__playwright__browser_type`, `mcp__playwright__browser_wait_for`
- **Criterion ids on tests**: an xUnit trait: `[Trait("Item", "P-<nnn>")]` on a parity test, `[Trait("AC", "AC-<n>")]` on a test of a spec

### Code analysis

- **Analysis**: `dotnet build --no-incremental -v q -nologo` (the analyzers at their recommended level, code style in the build and warnings as errors, from `Directory.Build.props`), then `dotnet format Deskizr.slnx --verify-no-changes`
- **Fix analysis**: `dotnet format Deskizr.slnx --exclude-diagnostics IDE0130`, by hand for the rest (private field names, IDE1006, and namespaces, IDE0130: `dotnet format` renames and moves nothing)
- **Formatter**: `dotnet format Deskizr.slnx --exclude-diagnostics IDE0130`
- **Warnings in the build**: every slice and every item leaves no new warning in the files it touched (compiler and analyzers); a rule is never switched off in `.editorconfig`, `Directory.Build.props` or with a suppression to get a build through.

### Pack values

- **Test projects**: `src/Test/Unit/Deskizr.Test.Unit.csproj`, `src/Test/Integration/Deskizr.Test.Integration.csproj`, `src/Test/Architecture/Deskizr.Test.Architecture.csproj`
- **Mutation threshold**: `80`
- **UI projects**: `src/Host/TicketDesk/Client/Deskizr.Host.TicketDesk.Client.csproj`
- **Tenant theming**: `no`
- **Design pages test**: `src/Test/Integration/Deskizr.Test.Integration.csproj`
- **Reference source**: `D:/source/Ports/Deskizr/ticketdesk @ 110dfedb3a819ea056d466181575a7fc55f9b9a9`
- **Port folder**: `_port/`
- **Port branch**: `port/<item id>-<short-name>` from `main`; the reference run, the analysis and the roadmap share `port/reference-run` from the same base
- **Stacks**: `ASP.NET MVC 5, EF6, OWIN and ASP.NET Identity 2 on the .NET Framework 4.6.2` to `Blazor WebAssembly on an Azure Static Web App with an ASP.NET Core API on an Azure App Service, EF Core and ASP.NET Core Identity, on .NET 10`
- **Reference run folder**: `D:/source/Ports/Deskizr/ticketdesk-run`
- **Packages held back** (BR-30): Lucene.Net 4.8.0-beta00018 held back by DEV-12; Lucene.Net.Analysis.Common 4.8.0-beta00018 held back by DEV-12; Lucene.Net.QueryParser 4.8.0-beta00018 held back by DEV-12 (the 4.8 line is a prerelease, the only one that runs on .NET 10)

### Verification Commands

The commands are in `.claude/spec-driven.json` under `verify.commands`, in the order build, unit tests, UI tests, integration tests, format or lint check that changes nothing. That file is the only place they are listed; a hook reads it too. The format check runs only in the feature gate, never in the slice gate. `verify.integration`: the Integration project, filtered by `FullyQualifiedName~<class>`.

Two gates run them, and for a port a third:

- **Slice gate**, at the end of every slice and of every reopened roadmap item: `node .claude/hooks/verify.mjs --slice <test> [<test>...]`.
- **Mutation check** (pack dotnet-shared): for a feature with a spec once, in the final review, after the feature gate and the code analysis, never per slice (no slice build, correct or verify job runs it or writes evidence): `node scripts/mutation-check.mjs --slice feature --base <the branch's base commit>`, its one evidence file `_specs/<FeatureName>/mutation-feature.md`. For a reopened roadmap item of the port, once per item after its item gate: `node scripts/mutation-check.mjs --slice <item id> --base <base commit> --evidence _port/items/<item id>/`.
- **Feature gate**, once in the final review: `node .claude/hooks/verify.mjs --feature`.
- **Reference gate** (pack porting): `node .claude/hooks/verify.mjs --reference <test> [<test>...]` runs `verify.reference` against the original: the reference run's Build, the solution's build, then the Integration project filtered as in the slice gate with `PARITY_TARGET=original`, whose `ParityFixture` runs the reference run's Reset (`--demo`, roadmap Q-4) and Start before the tests and its Stop after them.

- Single test or class: `dotnet test src/Test/<Project> --filter "FullyQualifiedName~<Class>"`; a parity test on the original with `PARITY_TARGET=original` set
- Commands are written with forward slashes (`src/Test/...`), never with backslashes.
- After a dependency or analyzer change, run a clean build for the proof: an incremental build can hide warnings.
