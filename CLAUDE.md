# Deskizr

Deskizr is the port of TicketDesk 2.5, an issue tracking system for IT help desks (ASP.NET MVC 5 on the .NET Framework 4.6.2), to Blazor WebAssembly on an Azure Static Web App, with its ASP.NET Core API on an Azure App Service, on .NET 10. The original lives read-only next to this project.

## Project settings

In this repository the porting process leads, as `.claude/rules/porting.md` says; its unit of work is the roadmap item. The skills and agents read the values below.

- **Reference feature**: none yet; item P-000, the parity harness, becomes the reference
- **Risk areas** (a human go before code): authentication and identity, personal data, database schema, email and notifications
- **Specs folder**: `_specs/`
- **Protected branches** (never build on them): `main`
- **Spec branch**: `feature/<short-name>` from `main`; one per spec, created by Claude when the spec starts, merged through a pull request
- **Commit format**: `<type>(<scope>): <desc>`
- **Guidelines**: testing, porting, architecture
- **Models** (recommended since kit 2.6.5): `build-slice` on Sonnet 5.5 (benchmark exp18: the same quality floor as Opus at 3.22 against 5.78 USD); spec writing (`investigate`, `write-spec`, `amend-spec`) and review (`spec-critic`, `spec-reviewer`, the final review) stay on the stronger model, Opus 5.5

### Test levels

- **Outer test**: not established yet: item P-000 establishes it
- **Integration test**: not established yet: item P-000 establishes it (for a page, a Presentation integration test that enters through the Blazor page on the real DI container, faking only the browser edge, the clock, auth and the backend client; for an endpoint or data access, a test against the real host with a real database)
- **Integration test location**: not established yet; the first item creates it
- **End-to-end browser test** (optional): not established yet
- **UI test**: not established yet: bUnit for what the integration test cannot observe
- **Unit test**: not established yet: item P-000 establishes it
- **Human check**: not established yet: item P-000 establishes it (how the port is started and where it answers)
- **Browser tool**: the Playwright MCP server
- **Criterion ids on tests**: not established yet: item P-000 decides it (proposed: an xUnit `Trait`)

### Code analysis

- **Analysis**: not established yet: item P-000 establishes it (proposed: `dotnet build -warnaserror -v q -nologo` with the built-in analyzers on, then `dotnet format --verify-no-changes`)
- **Fix analysis**: not established yet (proposed: `dotnet format`, by hand for the rest)
- **Formatter**: not established yet (proposed: `dotnet format <solution>`)
- **Warnings in the build**: every item leaves no new warning in the files it touched (compiler and analyzers); a rule is never switched off in `.editorconfig`, `Directory.Build.props` or with a suppression to get a build through.

### Pack values

- **Test projects**: not established yet: item P-000 creates them
- **Mutation threshold**: `80`
- **Reference source**: `D:/source/Ports/Deskizr/ticketdesk @ 110dfedb3a819ea056d466181575a7fc55f9b9a9`
- **Port folder**: `_port/`
- **Port branch**: `port/<item id>-<short-name>` from `main`; the reference run, the analysis and the roadmap share `port/reference-run` from the same base
- **Stacks**: `ASP.NET MVC 5, EF6, OWIN and ASP.NET Identity 2 on the .NET Framework 4.6.2` to `Blazor WebAssembly on an Azure Static Web App with an ASP.NET Core API on an Azure App Service, EF Core and ASP.NET Core Identity, on .NET 10`
- **Reference run folder**: `D:/source/Ports/Deskizr/ticketdesk-run`

### Verification Commands

The commands are in `.claude/spec-driven.json` under `verify.commands`, in the order build, unit tests, UI tests, integration tests, format or lint check that changes nothing. That file is the only place they are listed; a hook reads it too. The format check runs only in the feature gate, never in the slice gate. `verify.integration`: not set yet.

Two gates run them, and for a port a third:

- **Slice gate**, at the end of every item: `node .claude/hooks/verify.mjs --slice <test> [<test>...]`.
- **Mutation check** (pack dotnet-shared), after the slice gate: for a roadmap item `node scripts/mutation-check.mjs --slice <item id> --base <base commit> --evidence _port/items/<item id>/`.
- **Feature gate**: `node .claude/hooks/verify.mjs --feature`.
- **Reference gate** (pack porting): `node .claude/hooks/verify.mjs --reference <test> [<test>...]` runs `verify.reference` against the original. Not established yet: item P-000 establishes it.

- Not established yet: every level (empty target): item P-000 establishes the Verification Commands and the reference gate
- Single test or class: not established yet
- Commands are written with forward slashes (`src/Test/...`), never with backslashes.
- After a dependency or analyzer change, run a clean build for the proof: an incremental build can hide warnings.
