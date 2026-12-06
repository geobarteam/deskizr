---
name: analyse-source
description: "Phase 2 of a port: read the original application at its recorded commit and write the inventory of what it is made of (projects, dependencies, entry points, data model, features, cross-cutting parts), checked by port.mjs. Use when a port is set up and has no inventory yet, or when the original moved to another commit and the inventory must follow."
argument-hint: "Nothing, or the parts of the original to read again"
---

# Analyse the source

Phase 2 of the porting process (`.claude/rules/porting.md`). `run-reference` comes first: it makes the original run before it is analysed (BR-23). The original code at the recorded commit is the source of truth (BR-1); this skill reads only the original and writes only `_port/inventory.md`, made from `.claude/templates/port-inventory-template.md`. The port folder is the Pack value **Port folder** (default `_port/`); the original is the Pack value **Reference source**, its folder and its commit.

## 1. Start

1. Write down the start time (date and time): the cost row of the analysis needs it (BR-9).
2. Check the reference first: run `node scripts/port.mjs check`. When the reference is red (a line for `CLAUDE.md` or `.claude/spec-driven.json`), stop: say which fault, and that the owner resets the original or records the new commit. Never repair the original yourself.
3. Branch (BR-11): the analysis and the roadmap share one branch, named by the Pack value **Port branch**, from the up-to-date base. When the target is not a git repository or has no commit to branch from, stop and say so: the owner makes the first commit.
4. Read the stack guidance: the guideline of role `porting`, the rule under `.claude/rules/` whose first line after the frontmatter is `<!-- guideline: porting -->`, when one is installed. Find it by that line, not by its name. It says what to look for in the original's stack for each section below; without one, read by the sections alone.
5. Look for the reference run, `_port/reference-run.md`. When the reference run's artefact is missing, say so: `run-reference` comes first, and the final answer names it as the step that was skipped; the analysis may still go on, since it only reads. A need that waits for the owner does not stop the analysis (BR-25).

## 2. Read the original

Read the original only through its folder in the Pack value **Reference source**, at the recorded commit. This skill never changes, builds or runs the original, and writes nothing into its folder; the original is built and run only by the reference run, from a disposable copy (BR-7, BR-23).

Read, in this order, and note each finding with the source path it comes from:

1. **Projects**: every buildable unit and what it builds.
2. **Dependencies**: every library and service the original uses, with its version and its state on the target platform: available, successor or none.
3. **Entry points**: everything from which behaviour starts: routes and pages, services, background jobs, scheduled tasks, commands, message handlers.
4. **Data model**: every entity or table and what it holds, with its migrations or schema.
5. **Features**: what a user or the system can do, each one observable.
6. **Cross-cutting**: authentication and authorization, configuration, logging, error handling, caching, mail, localization, and how the original does each.

The code wins over a document, a comment or a name (BR-1). What reading cannot establish (a feature nobody can reach any more, a setting the code reads but no file holds, a job whose schedule lives outside the code) is a question, not a guess.

## 3. Write the inventory

Copy the template to `_port/inventory.md` when it does not exist yet, and fill every section in the template's order. Every row of Projects, Entry points, Data model, Features and Cross-cutting has an id (`PRJ-`, `EP-`, `D-`, `F-`, `X-` with a number) and at least one source path in backticks, relative to the original's folder, with forward slashes: a file, or a folder ending in `/`, optionally with `:<line>` or `:<from>-<to>`, never a wildcard. Ids never change once written: on a second run keep every existing id, add new ones after the highest, and mark a row whose source is gone instead of renumbering. No placeholder of the template may remain.

Each question goes into Questions as `Q-<n>`, with the recommended answer first (BR-8). Attended, you may also ask the owner; with `ZYGGY_JOB` set, put no question in the conversation: write it into the inventory, go on with everything that does not depend on its answer, and the final answer names the ids that wait.

## 4. End

End on `node scripts/port.mjs check` green: repair every line it names in the inventory, never in the original, and run it again until it prints `port check: green`.

Then write down the end time. The cost row of the analysis is: Start, End, Elapsed (from the two), agent cost `pending` (never estimated: the job runner or the owner writes the figure) and owner time `pending` (the owner's to write) (BR-9). This skill writes no other file, so the row goes into its final answer; `plan-roadmap` carries it into the roadmap's Costs row `analyse`.

The final answer:

- the check's last line, quoted;
- the counts per section and the ids of what could not be established;
- the cost row of the analysis;
- what waits for the owner: the question ids, each with its recommended answer;
- the next step: `plan-roadmap`, after the owner's commit of the inventory.

Commit only when the owner asks (BR-11).
