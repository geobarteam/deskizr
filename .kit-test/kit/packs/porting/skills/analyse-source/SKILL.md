---
name: analyse-source
description: "Phase 2 of a port: read the original application at its recorded commit and write the inventory of what it is made of (projects, dependencies, entry points, data model, features, cross-cutting parts), checked by port.mjs. Use when a port is set up and has no inventory yet, or when the original moved to another commit and the inventory must follow."
argument-hint: "Nothing, or the parts of the original to read again"
---

# Analyse the source

Phase 2 of the porting process (`.claude/rules/porting.md`). `run-reference` comes first: it makes the original run before it is analysed (BR-23). The original code at the recorded commit is the source of truth (BR-1); this skill reads only the original and writes only `_port/inventory.md`, made from `.claude/templates/port-inventory-template.md`. The port folder is the Pack value **Port folder** (default `_port/`); the original is the Pack value **Reference source**, its folder and its commit.

## 1. Start

1. Write down the start time (date and time): the cost row of the analysis needs it (BR-9); it goes into the inventory's Cost as Start.
2. Check the reference first: run `node scripts/port.mjs check`. When the reference is red (a line for `CLAUDE.md` or `.claude/spec-driven.json`), stop: say which fault, and that the owner resets the original or records the new commit. Never repair the original yourself.
3. Branch (BR-11): the reference run, the analysis and the roadmap share one branch, `port/reference-run`, from the up-to-date base named in the Pack value **Port branch**; when `run-reference` made it, switch to it. When the target is not a git repository or has no commit to branch from, stop and say so: the owner makes the first commit.
4. Read the stack guidance: the guideline of role `porting`, the rule under `.claude/rules/` whose first line after the frontmatter is `<!-- guideline: porting -->`, when one is installed. Find it by that line, not by its name. It says what to look for in the original's stack for each section below; without one, read by the sections alone.
5. Look for the reference run, `_port/reference-run.md`. When the reference run's artefact is missing, say so: `run-reference` comes first, and the final answer names it as the step that was skipped; the analysis may still go on, since it only reads. A need that waits for the owner does not stop the analysis (BR-25).

## 2. Read the original

Read the original only through its folder in the Pack value **Reference source**, at the recorded commit. This skill never changes, builds or runs the original, and writes nothing into its folder; the original is built and run only by the reference run, from a disposable copy (BR-7, BR-23).

Read, in this order, and note each finding with the source path it comes from:

1. **Projects**: every buildable unit and what it builds.
2. **Dependencies**: every library and service the original uses, with its version and its state on the target platform: available, successor or none. The port uses, for each, the latest stable version that supports the target, whose framework the Project settings fix (BR-30): a library with a maintained version on the target is noted as available, to be upgraded, whatever its version in the original; one with no maintained version on the target is noted with its maintained successor, for `plan-roadmap` to propose as a Replace recommended Approve; one with neither is a question. Parity is in behaviour, never in versions: no row is ever noted to keep an old version, and never proposed to keep an old version for parity's sake.
3. **Entry points**: everything from which behaviour starts: routes and pages, services, background jobs, scheduled tasks, commands, message handlers.
4. **Data model**: every entity or table and what it holds, with its migrations or schema.
5. **Features**: what a user or the system can do, each one observable.
6. **Cross-cutting**: authentication and authorization, configuration, logging, error handling, caching, mail, localization, and how the original does each.

The code wins over a document, a comment or a name (BR-1). What reading cannot establish (a feature nobody can reach any more, a setting the code reads but no file holds, a job whose schedule lives outside the code) is a question, not a guess.

## 3. Write the inventory

Copy the template to `_port/inventory.md` when it does not exist yet, and fill every section in the template's order. Every row of Projects, Entry points, Data model, Features and Cross-cutting has an id (`PRJ-`, `EP-`, `D-`, `F-`, `X-` with a number) and at least one source path in backticks, relative to the original's folder, with forward slashes: a file, or a folder ending in `/` (`port.mjs check` is red on a folder written without it), optionally with `:<line>` or `:<from>-<to>`, never a wildcard. A project is named by its folder or by its project file; either way the rows whose source paths lie in that folder refer to it. The lines a path names exist in the file: `port.mjs check` reads each `:<line>` and `:<from>-<to>` against it. Ids never change once written: on a second run keep every existing id, add new ones after the highest, and mark a row whose source is gone instead of renumbering. No placeholder of the template may remain.

Every row of Projects and Features also has a Size, the work to port it, on the one scale of the port: S fits in one session, M takes two or three, L more than three. Derive it from the lines of the original the row's source paths name, counted, not guessed: up to about 300 lines of the original S, up to about 1,000 M, more L. And a Risk, ⚠️ when it touches a risk area of the Project settings, otherwise empty: `plan-roadmap` takes both from there.

Code (a type, a call, an attribute, a setting's name) is written in backticks: angle brackets in backticks are code, no placeholder. An id named in the text (`Q-<n>`, `F-<n>`, ...) exists where it is defined, a question in this inventory's own Questions: `port.mjs check` is red on one that does not. A text that only looks like an id (a certificate's `X-509`) is written in backticks. A question of another artefact is named with that artefact before its id, `reference run Q-5` (and this inventory's are `inventory Q-12` in the other artefacts): `port.mjs check` looks it up there; it is never hidden in backticks.

Each question goes into Questions as `Q-<n>`, with the recommended answer first (BR-8). Attended, you may also ask the owner; with `ZYGGY_JOB` set, put no question in the conversation: write it into the inventory, go on with everything that does not depend on its answer, and the final answer names the ids that wait.

## 4. End

End on `node scripts/port.mjs check` green: repair every line it names in the inventory, never in the original, and run it again until it prints `port check: green`.

Then write down the end time. The cost row of the analysis is kept in the Cost section of the inventory, where `plan-roadmap` and `port.mjs cost` read it: Start, End, Elapsed (from the two), agent cost `pending` (never estimated: the job runner or the owner writes the figure, after this session or job ended) and owner time `pending` (the owner's to write) (BR-9). A run again keeps Start, moves End and adds its own elapsed time.

The final answer:

- the check's last line, quoted;
- the counts per section and the ids of what could not be established;
- the cost row of the analysis, as it stands in the inventory's Cost;
- what waits for the owner: the question ids, each with its recommended answer;
- the next step: `plan-roadmap`, once the inventory is committed.

This skill never commits on its own: it commits when the owner asks, in the session or in the text of the job the owner sent (BR-11).
