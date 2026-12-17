# Roadmap of the kit

The work the kit plans next, in order. Each item has an id (`E-<n>`), the owner's approval date, a size and the evidence it answers. Sizes: **quick fix** (one lessons slice, no spec of its own), **process change** (needs its own spec), **needs measuring** (measure first, then decide). Once built, an item names its version; the CHANGELOG holds the detail. Rejected proposals stay listed so they are not proposed again.

## Evidence (the Deskizr port, job reports)

Clean items (one build and one verify) cost 8 to 27 USD and 35 to 100 minutes. The three items with rework (P-001, P-004, P-005) cost about 100 USD together, roughly double. Builds ran 259 to 333 turns against a limit of 200. Each verify costs about 3 USD. P-005 lost a day waiting on owner decisions and on a browser walk that could not run. P-011 was reported done with its parity review NOT WALKED.

## Items

| Id | Item | Size | Approved by the owner | Evidence | State |
|---|---|---|---|---|---|
| E-1 | **Decisions before the build.** A pre-flight pass per batch reads the next roadmap rows of a port and lists every deviation, open question and scope doubt with a recommendation, so the owner answers them in one sitting before the items are built. | quick fix | 2026-12-12 | P-005 lost a day waiting on owner decisions; the items with rework cost roughly double | built in 3.30.0 (`port.mjs preflight`, `plan-roadmap` § Pre-flight of a batch, porting BR-32) |
| E-2 | **Rulings by class.** Owner rulings that recur become porting rules, so they stop being asked per item. Recorded: argument null-guard and EF Core mapping-line mutation survivors are accepted as a class (other survivors still need classification); no 401/anonymous route tests for items whose sign-in rule comes from an already accepted fallback policy; a verify may re-run the reference gate and the mutation check when the mutation run writes only under `artifacts/`. Port projects get a place for such class rulings. | quick fix | 2026-12-12 | The same rulings asked item after item; rework on P-001, P-004, P-005 | built in 3.30.0 (porting BR-33, the roadmap's `## Class rulings`) |
| E-3 | **Browser walk fails fast.** `port-item` checks in its first step that the project's Browser tool is available; when it is not, or when the parity review ends NOT WALKED, the item run reports failure (a job reports failed, not done) and says which tool names the job's allowed tools must carry, each written in full (a wildcard does not load an MCP server in a Zyggy job). | quick fix | 2026-12-12 | P-005's browser walk could not run; P-011 reported done with its parity review NOT WALKED | built in 3.30.0 (porting BR-34, `port-item` § 1 and § 5) |
| E-8 | **Cost records filled by Central.** The item's agent cost and job time are filled from the job reports by whoever accepts the item; only the owner's own time stays for the owner, and a missing owner time no longer holds the item's close. | quick fix | 2026-12-12 | Each item's agent cost stayed `pending` until the owner wrote it from the job reports | built in 3.30.0 (porting BR-9, BR-20, `check --close`) |
| E-4 | **A waiting item does not stop the line.** Where the roadmap shows no dependency, the next item may start while one waits for the owner. | process change, needs its own spec | 2026-12-12 | P-005 lost a day waiting on the owner | todo |
| E-5 | **Fewer turns per build.** Split large roadmap rows at planning time; gates print a short summary instead of full output. Measure first where the turns go. | needs measuring | 2026-12-12 | Builds ran 259 to 333 turns against a limit of 200 | todo |
| E-6 | **Benchmark the build.** Replay one finished item with variants (model, effort, with and without the reviewer sub-agent). | needs measuring | 2026-12-12 | Clean items 8 to 27 USD, 35 to 100 minutes; a verify about 3 USD | todo |

## Lessons of Deskizr P-011 and P-012 (batch approved 2026-12-12, built in 3.31.0)

Evidence from the Deskizr job reports of 2026-12-12; `_specs/PortLessons/spec.md` slice 13.

| Id | Lesson | Evidence | State |
|---|---|---|---|
| L-1 | The walk is done by hand; a refused script runner never stops it; NOT WALKED needs a named blocking step | P-011's and P-012's builds both ended NOT WALKED; P-012's reviewer walked W-1 then stopped at a refused `browser_run_code_unsafe`; a later job told to walk by clicking walked all seven flows of each item first time | built in 3.31.0 (porting BR-35) |
| L-2 | Preflight checks a row's scope against the later rows | P-012's row named 15 activities while P-013 and P-015 own two of them; the builder resolved it silently, the verify escalated it, the owner decided after the build | built in 3.31.0 (BR-32, BR-36, `port.mjs preflight`) |
| L-3 | A fault found only by the walk gets a parity test before `reviewed` | P-011's walk found three faults (date picker, leaving the page, Markdown tabs) that no parity test saw | built in 3.31.0 (BR-37, the note's `## Walk findings`, `port.mjs check`) |
| L-4 | A busy address names its process and the command to end it; walks run in the original's culture | Two P-011 jobs lost to the owner's own run holding the port's addresses; an earlier walk in another language had `2.5` refused and `12/24/2026` dropped on the original | built in 3.31.0 (BR-38, the run script's `start`) |
| L-5 | How a job works in the checkout: one command per call, no chains, no `$` or `~`, never switch in a worktree, output under `artifacts/` | 7 to 11 blocked tool calls per job before, 3 after a job text said so; one job switched branch in its worktree and the node could not finish; a parity report and two screenshots committed by earlier jobs turned the architecture tests red | built in 3.31.0 (BR-39, `port-item`, the parity reviewer, the spec-driven rules) |
| L-6 | A verify checks equivalent survivors and records flaky gates | The P-011 verify killed a mutant the evidence called equivalent; three P-004 sign-in tests failed once in P-012's feature gate and passed on re-run, cause unknown | built in 3.31.0 (BR-40, `mutation-check.mjs --verify`, the note's Flaky line) |

## Rejected

| Proposal | Rejected by the owner | Why |
|---|---|---|
| Running independent items of a port in parallel | 2026-12-12 | It can cause rework, and it is hard to review and to follow |
