# Handover: adapt the spec-driven kit after the first item of the Deskizr port

**For**: an agent that changes the spec-driven kit (its packs, skills, rules, templates and scripts) in the kit's own repository.
**From**: the session that ran roadmap item P-000 (the parity harness) of the Deskizr port, 2026-12-09, on kit 3.16.0.
**Owner**: decides what goes into the kit. Change 1 is the owner's explicit, standing wish; the others are findings with a recommended fix.

## Context you need

- **Deskizr** ports TicketDesk 2.5 (ASP.NET MVC 5, EF6, .NET Framework 4.6.2) to a Blazor WebAssembly client and an ASP.NET Core API on .NET 10. It is installed at kit level 2 with the packs `porting`, `porting-dotnet`, `dotnet-shared`, `azure-deploy`, `blazor-wasm-azure` and `dotnet-scaffold`.
- **The evidence** is in the Deskizr repository: `D:/source/Ports/Deskizr/deskizr`, branch `port/P-000-parity-harness`, commit `b54375f`. Read it there; every path below is relative to that repository. The kit's installed copies of the files you will change are under `.claude/` and `scripts/` there; change the kit's sources, not those copies.
- **The record** of what happened is `_port/items/P-000/note.md`, especially its section "Lessons for the pack".
- **Terms**: the *original* is the application being ported, run from a disposable copy (the *reference run*, `_port/reference/*.mjs`); the *port* is the new solution; a *parity test* runs the same assertion on both; the *reference gate* runs parity tests on the original, the *item gate* on the port (`.claude/hooks/verify.mjs`); the *parity reviewer* is the agent that compares both after an item is ported.

## The changes, in order of priority

Each change says what is wrong, where it shows, what to change, and how to know it is done.

### 1. Local SQL Server, never LocalDB, for the original and the port; the port's schema by DbUp (owner's standing rule)

**The owner's decision (2026-12-09, for all ports):** the original and the port both run on the developer's local SQL Server (`localhost`, Windows authentication), each in a named database of its own. SQL Server LocalDB is never used. The port's database is created and migrated only by its DbUp migrations project (`src/Migrations`, architecture BR-12); EF Core creates nothing.

**Why, beyond preference:** the original attached a LocalDB file database inside the disposable copy (`App_Data/TicketDesk.mdf`). The reference run's Build runs `git clean -fdx` in the copy, which deleted the database files while LocalDB still knew the database. The next Reset failed with Msg 5120, so every second reference gate run was red. On a server the database lives outside the copy, so cleaning the copy cannot break it.

**How Deskizr does it now** (read these as the reference implementation):
- `_port/reference/env.mjs`: `SQLSERVER` (default `localhost`, overridable by the environment variable `REFERENCE_SQLSERVER`), `DATABASE` (`TicketDeskReference`), `CONNECTION_STRING`, `SQLCMD` (`-S <server> -E -C -b`).
- `_port/reference/reset.mjs`: drops the named database on the server (never creates it: the original's own initializers create it on Start), empties `App_Data` of the other data (search index, file store), puts the copy's `Web.config` back to the recorded commit, then writes the connection string to the named database into it. Only the copy changes, never the original.
- `_port/reference/smoke.mjs`: reads the seeded records from the named database.
- `_tools/port.mjs reset`: drops and creates the port's database `Deskizr` on the same server and runs `dotnet run --project src/Migrations --no-build -- "<connection string>"`.
- `_port/reference-run.md`: needs N-5 (Machine: the local SQL Server) and N-6 (Data), and question Q-6 with the owner's answer.

**What to change in the kit:**
- `porting-dotnet` pack, guideline `porting-dotnet-framework.md`, section "What the original needs to run": in the **Data** and **Machine** rows, say that a LocalDB or `AttachDBFilename` connection string is redirected to a named database on the local SQL Server. The Reset script writes the connection string into the copy's config, drops that database, and lets the original's own initializers or migrations create it. The original is never changed. The server is a Machine need, Windows sign-in, with an environment variable naming another instance; no credential is written anywhere.
- Same guideline, section "The parity harness": the port's reset drops and creates the port's database on the same server and runs the DbUp migration runner.
- `porting` pack, skill `run-reference`: when it reads a LocalDB connection string, it plans the local SQL Server as above instead of LocalDB, without asking (the owner's standing choice). Keep a question only for the case where no local SQL Server answers.
- `dotnet-scaffold` pack: `scripts/scaffold.mjs` writes `Server=.` into the API's development connection string; keep a local server there (`.` or `localhost` are the same default instance), never LocalDB.
- Two `sqlcmd` details for the scripts: the newer `sqlcmd` encrypts by default, so pass `-C` to trust the local server's certificate. A check that reads data uses three-part names (`[Db].dbo.Table`), not `USE`, which prints a line that breaks the parsing of the output.

**Done when:** a new port's `run-reference` produces Reset, Start and Smoke scripts that use a named database on the local SQL Server; running Build, Reset, Start, Smoke and Stop twice in a row is green; no script or template mentions LocalDB except to say it is redirected.

### 2. `port.mjs` refuses the mutation check's own "nothing to mutate" line

**What is wrong:** `scripts/mutation-check.mjs` (pack `dotnet-shared`) prints `mutation: no production file or line changed since the base; nothing to mutate` and exits 0 when an item changed no mutable line (see its line 463). `scripts/port.mjs` (pack `porting`) accepts only `mutation: score…` or `no mutation check for this stack` as the note's Mutation proof line, so `port.mjs check` is red on an item set `ported` whose mutation check was green.

**The local patch in Deskizr**, approved by the owner, `scripts/port.mjs:787-788`:

```js
// The second form is what scripts/mutation-check.mjs prints, exit 0, when the item changed no mutable line (Deskizr P-000).
{ label: 'Mutation', pattern: /^(mutation: score|mutation: no production file or line changed since the base; nothing to mutate$|no mutation check for this stack$)/ },
```

**What to change:** put that pattern into the kit's `port.mjs`, and add the form to the porting rule's and the note template's description of the Proof lines, so the patch is not lost on the next kit update.

**Done when:** a note whose Mutation line is the mutation script's "nothing to mutate" line passes `port.mjs check` in state `ported`; a test of `port.mjs` covers it.

### 3. The WebAssembly client cannot be mutation-tested the way the kit assumes

**What is wrong:** Stryker.NET cannot compile a Blazor WebAssembly client project: its mutated top-level `Program.cs` fails with `CS8805: Program using top-level statements must be an executable`, and Stryker stops (exit 4). Separately, the parity tests drive the port in a browser as a separate process started from its build output, so they never load a mutant even when one compiles.

**The owner's decision (Deskizr roadmap Q-6, 2026-12-09):** client logic lives in view models and service delegates, which pages only inject (as the `blazor-wasm-azure` architecture rule already says). The mutation check proves that logic with in-process tests: view models in `src/Test/Unit/`, pages with bUnit in `src/Test/Integration/`, each seen red first beside the item's parity test. The client's `Program.cs` gets an explicit `Program.Main` in place of top-level statements so that Stryker.NET can compile the project. The parity tests stay the end-to-end comparison with the original, not the mutation proof.

**What to change:**
- `dotnet-scaffold` pack, template `ClientProgram.cs.txt`: an explicit `public static class Program { public static async Task Main(string[] args) … }` in place of top-level statements (the API's template already has an explicit `Main`).
- `porting` pack, skill `port-item`, step "The mutation check", and `porting-dotnet-framework.md`, section "The testing rules for a roadmap item": for a browser-driven port, say which tests the mutation check runs (the Unit and the in-process Integration tests, via `--test-project` or `--test-filter`), that parity tests driven out of process cannot kill mutants, and that client logic needs an in-process test of its own.

**Done when:** a scaffolded Blazor WebAssembly client builds under Stryker.NET (`node scripts/mutation-check.mjs` on a changed view model gives a score line, not exit 4), and the port-item text says how a client change is proved.

### 4. The scaffold writes wrong local addresses because of a byte order mark

**What is wrong:** in Deskizr the scaffold wrote the client's `wwwroot/appsettings.Development.json` with `"BaseAddress": "https://localhost:5001"`, an address nothing listens on. Cause: `dotnet new webapi` writes the API's `Properties/launchSettings.json` with a UTF-8 byte order mark; `scripts/scaffold.mjs`'s `httpsUrl` (line 664) reads it through `readJson`, which does not strip the mark, so parsing fails and the fallback `https://localhost:5001` is used (line 591). The client's `launchSettings.json` has no mark, so the API's `AllowedOrigins` got the client's real https origin.
Also: the scaffold writes no `wwwroot/appsettings.json` for the client, so a Release build of the client throws at start (`ClientRegistration` requires the address).

**What to change:** strip a leading `\uFEFF` in `readJson` of `scripts/scaffold.mjs`; write the client's `wwwroot/appsettings.json` too; pair the addresses consistently (the API's https or http profile with the client's same profile, both ways).

**Done when:** after `scaffold.mjs apply`, the client's settings name the API's real local address, the API's `AllowedOrigins` names the client's, and `dotnet run` of both (same profile) lets the client call the API.

### 5. The client's API address: the rule and the templates use different keys

**What is wrong:** the `blazor-wasm-azure` rule ("Client to API") says the address is `DownstreamApi:BaseUrl`; the `dotnet-scaffold` templates read and write `Api:BaseAddress` (`ClientRegistration.cs.txt`, `sample/SamplesPageTests.cs.txt`, `identity/SignInPageTests.cs.txt`, and `scaffold.mjs` line 591). Deskizr kept the scaffold's key; a reviewer could quote the rule against it.

**What to change:** pick one key and use it in both packs (the rule, the templates, the script).

**Done when:** a search for both keys across the kit finds only one of them.

### 6. The parity harness itself should be a template of the `porting-dotnet` pack

**What happened:** P-000 wrote the harness by hand. It worked on the first green run and can be reused as is:
- `src/Test/Integration/Parity/ParityFixture.cs`: an xUnit collection fixture; `PARITY_TARGET=original` runs the reference run's Reset (`--demo`) and Start, otherwise the port's reset and start; installs Chromium for Playwright and opens a headless browser; on dispose it stops the application it started, **always**, even when a test failed.
- `src/Test/Integration/Parity/ParitySelectors.cs`: one selector map per application (decided by the owner as roadmap Q-3 in Deskizr).
- `src/Test/Integration/Parity/AboutParityTests.cs`: the first parity test.
- `_tools/port.mjs`: the port's `reset`, `start` and `stop`, the Human check (pid files and logs under `artifacts/port-run/`).
- `.claude/spec-driven.json`: `verify.commands`, `verify.integration` and `verify.reference` (the reference gate's commands are the reference run's Build, the solution's build, and the integration project filtered, with `env.PARITY_TARGET=original`).

**Why the stop sits in the fixture:** `verify.mjs` stops at the first red command (`.claude/hooks/verify.mjs:223`), so a Stop placed as the last gate command would never run after a red parity test and would leave the original running. Either keep Start and Stop in the fixture (as Deskizr does) or give `verify.reference` a list of commands that always run at the end (an `after` list) and say so in the porting rule.

**Small traps to put into the template:** the xUnit collection definition cannot be named `…Collection` (analyzer CA1711 with warnings as errors), Deskizr names it `ParityGroup`; set Playwright's default expect timeout to about 30 s, because a WebAssembly page renders only once its runtime has loaded.

**What to change:** add these files as templates of `porting-dotnet` (or `dotnet-shared`), with placeholders for the ports and the selectors, and let the parity harness section of `porting-dotnet-framework.md` and the skill `scaffold-solution` (step 5, which today writes `verify.commands` but not `verify.integration` or `verify.reference`) point to them.

**Done when:** a new port's P-000 can write its harness from the templates and fill in only the addresses and the first test.

### 7. The parity review: false faults and a flaky gate caught only by chance

**What happened:**
- The first review's verdict had to be discarded: `port-item` compares `git status --porcelain` before and after the reviewer, and paths outside `artifacts/` changed. One was the Playwright browser tool's own output folder `.playwright-mcp/` (snapshots and console logs it writes in the working folder); the others were a kit update the owner installed during the review. Neither was the reviewer's fault.
- The second review found the reference gate red on every second run in a row (change 1's cause). It was found only because the reviewer happened to run the gate twice.

**What to change:**
- Add `.playwright-mcp/` to the `.gitignore` lines the kit writes or checks (the scaffold's BR-3 list and the porting set-up), or configure the browser tool's output folder under `artifacts/`.
- In `port-item`, before discarding a verdict, tell apart a change the reviewer could have made from one it could not (the kit's own install files, a folder the browser tool writes); at the least, name this case in the skill so the owner is asked instead of the verdict being lost.
- In `run-reference` and `port-item`: run the reference gate twice in a row once, when the harness is set up (P-000) and whenever the reference scripts change, as the proof that Reset brings the original back to the same first state.

**Done when:** a review that only causes `.playwright-mcp/` output is not discarded; a reference run whose Reset is not repeatable is caught before the first item is `ported`.

### 8. Smaller points

- `scripts/scaffold.mjs` reports the `.gitignore` lines BR-3 needs but does not add them; Deskizr added them by hand. Add them, or say in `scaffold-solution` that the skill adds them.
- Files the kit writes are LF, and Git on Windows turns them into CRLF on checkout. A skill or script that edits a kit artefact by exact text must not assume LF (a Deskizr edit failed on this). The kit's own checkers already read both.

## What not to change

- Everything about the order of BR-4 (green on the original, red on the port, green on the port, then the mutation check) worked as written.
- The parity reviewer's reports were accurate and useful; only the discard rule of change 7 needs care.

## Where to report back

When a change is made, the owner updates Deskizr with `/setup` from the kit folder. Changes 2 and 5 then replace Deskizr's local patch and choice; nothing else in Deskizr depends on how they are solved.
