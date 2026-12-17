---
name: run-reference
description: "Phase 1 of a port: before the original application is analysed, read what it needs to be built, to start and to be used, make each need available in a disposable copy, and see the original answer a smoke check there, recorded in the reference run and checked by port.mjs. Use when a port is set up and has no reference run yet, when the owner supplied or decided what the reference run waited for, or when the original moved to another commit."
argument-hint: "Nothing, or the needs to take up again"
---

# Run the reference

Phase 1 of the porting process (`.claude/rules/porting.md`, BR-23 to BR-25). The original's behaviour when it runs is the baseline of every parity test (BR-1, BR-4), so the original is made to run before it is analysed. This skill writes only `_port/reference-run.md`, made from `.claude/templates/port-reference-run-template.md`, and the scripts under `_port/reference/`; the disposable copy it makes lies outside the project. The port folder is the Pack value **Port folder** (default `_port/`); the original is the Pack value **Reference source**, its folder and its commit.

**Unattended** (`ZYGGY_JOB` set): the Reference run folder lies outside the project, and the smoke check needs a local network call; a sandboxed job may do neither, so it cannot build or start the original. Such a run reads the original, writes the scripts and the needs, records the questions and stops, after `node scripts/port.mjs check`: each need it has a script for is `scripted`, every command and the Proof stay `not established yet`, and the scripts it wrote stand under Scripts not run yet. Build, start and smoke check are run attended, in a session the owner starts: that session goes on from § 4.

## 1. Start

1. Write down the start time (date and time): the reference run's cost needs it (BR-9).
2. Check the reference first: run `node scripts/port.mjs check`. When the reference is red (a line for `CLAUDE.md` or `.claude/spec-driven.json`), stop: say which fault, and that the owner resets the original or records the new commit. Never repair the original yourself.
3. Branch (BR-11): the reference run, the analysis and the roadmap share one branch, `port/reference-run`, from the up-to-date base named in the Pack value **Port branch**. When the target is not a git repository or has no commit to branch from, stop and say so: the owner makes the first commit.
4. Read the stack guidance: the guideline of role `porting`, the rule under `.claude/rules/` whose first line after the frontmatter is `<!-- guideline: porting -->`, when one is installed. Find it by that line, not by its name. It says, per kind of need, what to look for in the original's stack and how it is made available; without one, read by the kinds alone.
5. When `_port/reference-run.md` exists, this is a run again: see § 6 first.

## 2. Read what the original needs

Read the original only through its folder in the Pack value **Reference source**, at the recorded commit. This skill never writes, builds or installs anything in the original's folder, and never changes anything of the original to make it run (BR-7, BR-13): what it needs is made available around it.

List every need, each as one row of Needs with an id (`N-1`, `N-2`, ...), the need in words, its kind, the source path that shows it (in backticks, relative to the original's folder, with forward slashes), who supplies it (`Claude` or `owner`), where it stands and its state. The kinds (BR-23):

- **Build**: the tool chain and its version, a package feed, a library referenced from a local path.
- **Data**: each database or data store, its engine and version, and what creates its schema and its first data.
- **Configuration**: each setting the code reads that no file of the original supplies.
- **Licence**: a licence file or key that the code or a library checks.
- **Machine**: what must be installed or switched on where it runs: a server, a service, a component, a certificate, a scheduled task.
- **External service**: each system it calls, and whether it starts without it.
- **Install step**: an installer, a set-up wizard, a first-run step, a manual step of a document.

The code wins over a document (BR-1). What reading cannot establish is a question, not a guess.

## 3. Make each need available

Make the disposable copy in the Pack value **Reference run folder**: a clone or an export at the recorded commit, made from outside the original; never a worktree of the original, which would write into its repository. The copy is made again by the Build command whenever it is lost.

- **What Claude can make** (a local database from the original's own schema, seeded data, a configuration file with local values, a stand-in for an external service): make it with scripts under `_port/reference/`, write in Where what makes it available, and set the state `provided`, or `stubbed` for a stand-in, once its script ran. While the script exists and has not run yet, the state is `scripted`, with the script's path in backticks in Where (`port.mjs check` checks that it exists). The reference data is seeded or anonymised (BR-24).
- **A database on the local SQL Server** (the owner's standing choice for every port): when the original's data is a SQL Server database, the original runs in a named database of its own on the developer's local SQL Server (`localhost` or `.`, the default instance), with Windows sign-in; an environment variable names another instance, and no credential is written anywhere. The server is a Machine need, provided by the developer's machine. When a connection string of the original names LocalDB or attaches a file (`AttachDBFilename`), plan its redirect to a named database on the local SQL Server without asking: the Reset script puts the disposable copy's configuration back to the recorded commit, writes the connection string into it, drops that database when it exists, and lets the original's own initializers or migrations create it on Start; the original is never changed. Ask a question only when no local SQL Server answers; that need is then `waiting`. A script calls `sqlcmd` with `-E -C -b` (Windows sign-in, the local server's certificate trusted, a SQL error ends it non-zero); a check that reads data names its tables with three-part names (`[Db].dbo.Table`), never `USE`.
- **What is off in the original** (the original itself leaves it switched off, such as a telemetry key it ships empty): nothing is made for it. Write it `provided`, supplied by `Claude`, with Where beginning `off in the original`, followed by what shows it off; it never waits.
- **What only the owner can supply** (a licence, a key, a backup, credentials, an installer): write it as `waiting`, with in Where the place where the owner is to put it: an absolute path in backticks, with forward slashes, outside the project and outside the original. When a choice is the owner's (which licence, whether a need may be left out), add a question. A need the owner decides not to supply is `left out`, with the id of the answered question in Where, written without backticks: a question of the reference run itself, Q-3 or reference run Q-3 as plain text (a text in backticks is code, not an id, and `port.mjs check` does not read it); a question of another artefact (inventory Q-3, roadmap Q-3) does not count.

No secret is written into the reference run, a script or any file of the project, and nothing the owner supplies is copied into the port folder or committed (BR-24): the artefact says that a thing is needed and where it stands, never its content. A script reads a supplied thing from the place its need names. A secret Claude generates, such as the test password of the first administrator a set-up wizard creates, stands in the Pack value **Reference run folder**, outside the project and outside the original, never in an artefact or a script: the artefact names its place, and a script reads it from there. Claude never asks a production system for data; a copy of production data is used only on the owner's decision, recorded as an answered question. The original is never started against a production database or a live external service: a stand-in takes its place, or it is left out.

## 4. Make the original run

Attended only (see Unattended above). When no need is `waiting`: build the copy, reset its data to the first state, start the original from the copy, run the smoke check (one request or command the original answers), and stop it. Each step is a script under `_port/reference/`, run from the project's root.

Start refuses when its address already answers: an original left running from an earlier run, or started by hand to read its pages, would otherwise answer in place of the one Start begins, and Reset would drop its data under it. Start records the pid of what it began, and Build keeps the reference state folder with that pid file through its clean (or the folder stands outside the copy), so Stop still finds it. A process is never ended by the port it listens on: on Windows a web server may listen through http.sys, so the port's owner is the System process, PID 4. Stop ends it by the recorded pid or, when the pid file is lost, by its process name and its command line, the one that names the run copy. Stop checks the process's name and its command line before it ends it: it ends a recorded pid only when its process is named as the one Start began and its command line names the run copy. After a restart the recorded pid may belong to another program, which is left running, and a pid file whose process is gone is removed. When Stop cannot check the process (the process list cannot be read), it says so and leaves the pid file: it neither ends the pid nor says the process had ended. The original's port lies below 49152, outside the dynamic range where Windows reserves excluded port ranges at start-up: an address in one cannot be registered (the server's log shows 0x80070020) though no process holds it. Check the port against `netsh interface ipv4 show excludedportrange protocol=tcp`, and when the original's own configuration names a port above 49152, Start serves the copy on one below it, never changing the original. Start fails as soon as its child ends, without waiting for its deadline, and prints the last lines of its log written fresh per start, naming the excluded-range check when the log shows 0x80070020.

Record the five commands (Build, Reset, Start, Smoke check, Stop) and, under Proof, the smoke check's last output line with the date, only when they ran.

Reset is repeatable: the reference gate wraps Reset, Start and Stop around the parity tests, so once the parity harness exists the reference gate is run twice in a row, both green: first when `P-000` sets the harness up, and again whenever a reference script changes (this skill runs it twice when it changes one on a run again). A second red run is a fault of the reference scripts (a database, a file or a process the first run left behind), repaired in them before any item is `ported`.

Build and Reset keep what they made while it still holds, so a gate run again costs the tests and little more (BR-31 of the porting rule; in the Deskizr port the reference gate went from 4 to 10 minutes down to about 30 seconds). Both use `scripts/reference-cache.mjs`, installed with the pack: a stamp per result, in the reference state folder. **The build:** after a build that ended well, Build writes a stamp of the recorded commit and the build's own options. When the copy is at the recorded commit, its tracked files are unchanged (but the configuration Reset writes), its build output is there and the stamp matches, Build skips its clean and its build and says it is up to date; `--force` builds again. The stamp is removed before a build starts, so a build that fails leaves none. **The data:** when Reset seeds the parity tests' data by running the original (a start, a request, a stop), it then takes a snapshot of the seeded data (a backup of the database, a copy of the data folder the seeding filled) into the reference state folder, outside the project and the original, with a stamp of the commit, the settings Reset writes into the copy's configuration and the seeding's version, and the local date when the original's seed takes its dates from the clock (a snapshot then serves the day it was taken). A later Reset whose stamp matches puts the configuration back as before and restores the snapshot in place of the seeding; one whose stamp does not match seeds as before and replaces the snapshot; `--seed` always seeds. The seeding stays the fallback and the proof: the smoke check's Seeded data line is read after a Reset either way.

The data of the parity tests: Reference's Parity data names the data set the parity tests use (the owner's choice, such as demo data) and what seeds it, or says none. When it names one, a proof that the data is there is required: the smoke check, run after Reset and Start, also reads something only the seeded data shows (a record the seed writes and an empty database lacks), and that line stands under Proof as Seeded data, with the date. A setting that seeds nothing, or a second one that sends an empty database to a set-up wizard, shows up there; until the line stands the reference run is not green. While something waits, or a step has not run, the command or the Proof stays `not established yet`: a state is never set ahead of its proof (BR-6). A script that exists and has not run stands under Scripts not run yet, by its command's label, never under Commands; once it ran, its line moves to Commands and each need it makes available leaves `scripted`.

When, with every need supplied, the original still does not build, start or answer, stop (BR-13): record the command and its failure; a need the reading missed is added as a new row; the original is never changed to make it run.

## 5. Questions

Each question goes into the reference run's Questions as `Q-<n>` (the artefact's own numbers), with the recommended answer first (BR-8). A question of another artefact is named with that artefact before its id, `inventory Q-12` or `roadmap Q-3`, never hidden in backticks; the other artefacts name this one's as `reference run Q-5`. Attended, you may also ask the owner; with `ZYGGY_JOB` set, put no question in the conversation: write it into the artefact, go on with everything that does not depend on its answer, and the final answer names the ids that wait.

## 6. Run again

Run again, after the owner supplied something or answered a question, the skill keeps every id and takes up what waited: a `waiting` need whose thing now stands where Where says becomes `provided`; an answered question is applied; a new need gets the next free id. When the original moved to another commit, make the copy again and read the needs again for what changed. Then go on from § 4.

## 7. End

End on `node scripts/port.mjs check` green: repair every line it names in the reference run or its scripts, never in the original, and run it again until it prints `port check: green`. No placeholder of the template may remain. Code (a command, a setting's name, a type) is written in backticks: angle brackets in backticks are code, no placeholder. A source path's lines exist in the file, and every id the reference run names (`N-<n>`, `Q-<n>`) is its own; a text that only looks like an id is written in backticks. A green check is about form, not about the run: while the reference run is not green, the check adds the line `port check: the reference run is not green, waiting: <ids>`, and the final answer says so.

Then write down the end time. The reference run's Cost, who fills each figure and when (BR-9): Start, End and Elapsed (from the two) are written by the skill, now (a run again keeps Start, moves End and adds its own elapsed time); agent cost `pending`, never estimated: the job runner or the owner writes the figure after this session or job has ended, from what it cost (a run again adds its figure); owner time `pending`: the owner writes their own time on the reference run once it is green (supplying the needs, answering the questions). Both are written before the close at the latest: `check --close` is red while one is `pending` (BR-20). When `_port/roadmap.md` exists already, write the same figures into its Costs row `reference run` yourself; otherwise `plan-roadmap` carries them there.

The final answer:

- the check's last line, quoted;
- the needs per kind, and the smoke check's result, or why the original does not run yet;
- what waits for the owner: each `waiting` need with the place where the owner is to put it, and the question ids, each with its recommended answer;
- the reference run's cost;
- the next step: `analyse-source`, which goes on meanwhile when a need waits (BR-25); after the owner supplied what waits, `run-reference` again.

This skill never commits on its own: it commits when the owner asks, in the session or in the text of the job the owner sent (BR-11).
