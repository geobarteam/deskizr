---
name: port-item
description: "Phase 4 of a port: port one roadmap item, test-first against the original. Parity tests from the original code, seen green on the original with the reference gate, seen red on the port, then the code until the item gate and the mutation check are green, and the port note complete with the item's flows; the item is `ported`, then handed to the parity reviewer, whose verdict PARITY makes it `reviewed` (on NOT WALKED, the owner's manual validation, on the next run). Use when the roadmap is decided and port.mjs next names an item, or to port a given item that is free, or to take up an accepted item in which a difference with the original was found, or to give an item accepted before the reviewer existed its parity review."
argument-hint: "Nothing (the next item), or the id of an item that is free, or of an item the owner validated after NOT WALKED"
---

# Port an item

Phase 4 of the porting process (`.claude/rules/porting.md`, BR-4 to BR-6, BR-28), and the hand-off to phase 5, the parity review (BR-29). The unit of work is one roadmap item. This skill writes the item's parity tests, its code in the target, `_port/items/<id>/note.md`, made from `.claude/templates/port-note-template.md`, the item's mutation evidence `_port/items/<id>/mutation-<id>.md`, and the item's row of `_port/roadmap.md`. It never changes anything in the original: the original is read only through its folder in the Pack value **Reference source**, at the recorded commit, and built and run only from the disposable copy of the reference run (BR-7). The port folder is the Pack value **Port folder** (default `_port/`).

**Unattended** (`ZYGGY_JOB` set): an item needs four things a sandboxed job may lack: the original running, which means the Reference run folder and its processes outside the project, and the local network calls the reference gate makes to them; the package feed, to restore and build the port; a browser for the walk-through; and a subagent for the parity reviewer. Such a run does what it can without them and stops where one is missing, never setting a state ahead of its proof (BR-6): without the original running, the reference gate does not run and the item stays `in progress`, the final answer naming the parity tests that wait for it; without the package feed, the item gate does not run and the item stays `in progress` as well; without a subagent, the item stays `ported` and waits for its parity review (BR-13); without a browser, the reviewer's verdict is at best NOT WALKED, the item stays `ported`, the owner validates its flows by hand, the manual validation of BR-29, and no further item starts until then. What the owner runs attended to go on is named in the final answer.

## 1. Start

1. Write down the start time (date and time): the item's cost needs it (BR-9).
2. Choose the item: the item `node scripts/port.mjs next` names, or a given one that is free (`todo`, every dependency `reviewed`, `accepted` or `dropped`, every deviation of it approved). Exit 3 means the port waits for the owner (every `todo` item waits, or an item waits for the owner's manual validation, BR-29): stop with the ids it lists (BR-13); exit 4 means nothing is left to port. An item it reports as an approved Drop is set `dropped`, not ported. Given the id of a `ported` item whose note holds NOT WALKED and the owner's Walk-through line, set it `reviewed` as § 5 says, and do nothing else for it. When the reference run is not green (`_port/reference-run.md` missing, a need `waiting`, a command or the smoke check's result not recorded), do not start: no item leaves `todo` before the original runs (BR-25); name what it waits for and `run-reference` as the next step.
3. Run `node scripts/port.mjs check` first: when the reference is red, stop and say which fault (BR-13).
4. Branch (BR-11): create the item's branch, named by the Pack value **Port branch**, from the up-to-date base, and switch to it. Set the item `in progress` in the roadmap.
5. Copy the note template to `_port/items/<id>/note.md`; write the start time into its Cost.
6. Read the stack guidance: the guideline of role `porting`, the rule under `.claude/rules/` whose first line after the frontmatter is `<!-- guideline: porting -->`, when one is installed. Read the testing guideline too, the rule whose first line is `<!-- guideline: testing -->`, when one is installed: its rules (the order, T-1 to T-13, R-1 to R-7) hold for the item as for a slice. Find both by that line, not by name.

An item taken up after it was `accepted`, because a difference with the original was found, goes back to `in progress`, and a parity test that shows the difference comes first: green on the original, red on the port; then the code.

## 2. Read the original

Read the item's source paths in the original (the roadmap row and the inventory ids it covers) and list each observable behaviour: inputs, outputs, state, side effects, validation, authorization, error paths. The code wins over a document, a comment or a name (BR-1). For an item marked ⚠️, list every case the original enforces (for an authorization rule: every role against every protected action it names, with the refused case of each) (BR-12). What reading cannot establish is a question, not a guess.

## 3. The parity tests, in the order of BR-4

1. **Green on the original.** Write the parity tests, one or more per behaviour, at the entry point where the behaviour shows. Run them against the original, started from its disposable copy as the reference run starts it (its Reset and Start commands), with the reference gate, `node .claude/hooks/verify.mjs --reference <test> [<test>...]`: green. A test that stays red there describes the reading, not the original: correct the test, never the original; when it seems right, stop and record what the original does (BR-13). The reference gate never counts as the port's verification. For `P-000`, the parity harness, the reference gate is run twice in a row, both green, to prove Reset repeatable; and again whenever a reference script changes. A second red run is a fault of the reference scripts, repaired in them before any item is `ported`.
2. **Seen red on the port.** Run the same tests against the port before its code exists: red, because the code is missing. Record the failure's message.
3. **Green on the port.** Port the code with the testing guideline's rules until the same tests are green with the item gate, `node .claude/hooks/verify.mjs --slice <test> [<test>...]`.
4. **The mutation check.** Then the stack's mutation check on the lines the item changed, by the command the stack guidance names, with its evidence in the item's folder: `_port/items/<id>/mutation-<id>.md`. A survivor is killed by a new or stronger parity test, seen green on the original and red on the port first. When the item changed no mutable line, the mutation check prints its own line and exits 0: the Proof line is that line, exactly, `mutation: no production file or line changed since the base; nothing to mutate`. A stack without a mutation check: the Proof line says "no mutation check for this stack". In a browser-driven port (its pages run in the browser), the mutation check runs the in-process tests, the Unit tests (view models) and the in-process Integration tests (API tests, page tests), selected with `--test-project` or `--test-filter`: a parity test driven in a browser out of process cannot kill a mutant, so client logic the item changes gets an in-process test of its own, seen red first beside the item's parity test.
5. **The note is complete** (§ 4).

BR-5: a parity test asserts the same on both code bases. A test that asserts differently, or runs on one of the two only, carries the id of an approved deviation (`DEV-<n>`). Any other difference is a defect of the port or of the test: it is never resolved by changing the original, weakening the assertion or skipping the test. When parity cannot be reached without a deviation nobody decided, stop (BR-13): propose the deviation in `_port/deviations.md` with a recommendation, and never write its decision (BR-3).

## 4. The port note

Fill every section of the note; no placeholder of the template may remain. Code (a type, a test name, a call) is written in backticks: angle brackets in backticks are code, no placeholder. A source path's lines exist in the file, and every id the note names exists where it is defined (an item in the roadmap, a question in the note or the roadmap); a text that only looks like an id is written in backticks:

- **Item**: the id, the name and the class from the roadmap.
- **Source paths** and **Target paths**: what was read in the original, what was written in the project.
- **Behaviour**: each observable behaviour, its source and the parity test that pins it.
- **Flows**: write the item's flows into the note, each flow a user walks in a browser to use a behaviour of the item, `W-<n>`, with its steps from the page it starts on and its outcome, from the original's code and from the original as it runs (BR-28). When no behaviour of the item is seen in a browser, the None line stands in the place of the table, with why it has none: its parity tests at the entry point are then its end-to-end comparison. Do not walk them yourself as proof: nobody grades their own work (BR-6), and the walk-through is the parity reviewer's.
- **Deviations**: the `DEV` ids the item's tests carry, or none.
- **Proof**: the four lines, each from its run: the reference gate's last line, the failure seen red on the port, the item gate's last line, the mutation check's score line.
- **Review**: left as the template has it until the parity reviewer answers (§ 5); then the Verdict line and the reviewer's Walk-through line, from the reviewer's answer and its report.
- **Questions**: the item's questions, `Q-<n>`, each with its recommended answer first. A bare `Q-<n>` in the note is its own or the roadmap's; a question of another artefact is named with that artefact before its id, `inventory Q-12` or `reference run Q-5`, never hidden in backticks.
- **Cost** and **Lessons for the pack**: the figures of § 6; what the pack's texts should say after this item, or none.

## 5. The state and the parity review

Set the state from the proof, never ahead of its proof (BR-6): `ported` only when the four Proof lines stand from their runs and the note is complete; otherwise the item stays `in progress` and the final answer says what is missing. On its own proof this skill sets the state never beyond `ported`: `reviewed` comes only from the parity reviewer's verdict PARITY, or on NOT WALKED from the owner's Walk-through line, `accepted` only from the owner.

Check the note with `node scripts/port.mjs check`: green (it reads every note in the port folder, and from `ported` on it needs the four Proof lines). Repair every line it names, never in the original.

Then the parity review (phase 5). Nobody grades their own work: the walk-through is the parity reviewer's, never this session's (BR-6, BR-28).

1. Record `git status --porcelain` before you start the reviewer.
2. Start the `parity-reviewer` agent with the item id only: nothing from this session, no summary, no claim of the note.
3. When it answers with its one line, run it again, `git status --porcelain`, and compare: when a path outside `artifacts/` changed between the two, discard its verdict: write nothing under Review, the item stays `ported`, and the final answer names the paths that changed, as a fault of the reviewer, which changes no file but its report (BR-6). The discard holds also for a path the reviewer could not have written, such as a file of a kit install or a browser tool's output folder that is not ignored: then the final answer says that the change may not be the reviewer's fault, names the paths, and tells the owner they can start the review again once the tree is as it should be. Otherwise read the report file it names, `artifacts/<id>-parity-report.md`.
4. Write the Verdict line into the note's Review from that line: `- **Verdict**: <verdict>, <date>, <report path>`. For an item with flows, when the report says every flow was walked on both applications and is equivalent, write the reviewer's Walk-through line under it: `- **Walk-through**: <n> flows EQUIVALENT, <date>`, `<n>` being the number of the note's flows.
5. Set the state from the verdict:
   - PARITY: set the item `reviewed` in the roadmap, and run `node scripts/port.mjs check` again: green.
   - DIFFERENCES: the item goes back to `in progress`; for each difference the report names, a parity test that shows it comes first (green on the original, red on the port), then the code, then the gates, the mutation check and the parity review again.
   - NOT WALKED: the item stays `ported`, with the Verdict line and no Walk-through line. Stop and ask the owner for the manual validation of the item's flows, naming the item, its flows and the report (BR-13): the owner walks them in both applications and writes the Walk-through line, marked as the owner's (`, by the owner` at its end). Start no further item until then: `node scripts/port.mjs next` names none while it waits (BR-29). Never write the owner's Walk-through line yourself, and never set the item `reviewed` on NOT WALKED before that line stands. Once the owner's Walk-through line stands in the note, the next run of this skill on that item sets it `reviewed` in the roadmap and runs `node scripts/port.mjs check` again: green; the owner does not set the state.

When the reviewer cannot be started (a job's permissions may refuse the agent), the item stays `ported`, nothing is written under Review, and the parity review and the walk-through wait: the final answer names the item as waiting for its parity review (BR-13).

An item `accepted` before the parity reviewer existed gets its parity review the same way: `node scripts/port.mjs check` is red on it until its Verdict line stands.

## 6. Questions and cost

A question that concerns this item goes into its note, one that concerns the port into the roadmap's "Questions for the owner", each with the recommended answer first (BR-8). Attended, you may also ask the owner; with `ZYGGY_JOB` set, put no question in the conversation: write it down, go on with everything that does not depend on its answer, and the final answer names the ids that wait. An item that depends on an undecided deviation or question is not started.

Write down the end time. The item's Cost, in the note and in its roadmap row, is: Start, End, Elapsed (from the two), agent cost `pending` (never estimated: the job runner or the owner writes the figure) and owner time `pending` (the owner's to write) (BR-9). `node scripts/port.mjs cost` prints every cost row, the totals, and each figure that is still pending or empty.

## 7. The record

Stop after the item (BR-13) and start no next item by yourself. The final answer is the item's record:

- the item, its state and its branch;
- each behaviour with its parity test, and the deviation it carries, if any;
- each flow (`W-<n>`), or the None line and why;
- the reference gate's last line, the failure seen red on the port, the item gate's last line, each quoted;
- the mutation check's score line and each survivor with its classification;
- the verdict of the parity review, its report's path and the Walk-through line, or why there is none;
- what waits for the owner: the manual validation of the flows on NOT WALKED, the parity review when the reviewer could not be started, the questions and deviations by id, each with its recommended answer;
- the item's cost.

This skill never commits on its own: it commits when the owner asks, in the session or in the text of the job the owner sent (BR-11).
