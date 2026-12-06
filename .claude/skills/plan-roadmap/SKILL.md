---
name: plan-roadmap
description: "Phase 3 of a port: turn the checked inventory into one roadmap for the whole application (items in execution order by dependency, the parity harness first, each classified Port, Redesign, Replace or Drop) and propose every deviation for the owner to decide, checked by port.mjs. Use when the inventory is green and there is no roadmap yet, or when the owner rejected a deviation and its item must be reclassified."
argument-hint: "Nothing, or the items to plan again"
---

# Plan the roadmap

Phase 3 of the porting process (`.claude/rules/porting.md`). This skill writes only `_port/roadmap.md` and `_port/deviations.md`, made from `.claude/templates/port-roadmap-template.md` and `.claude/templates/port-deviations-template.md`. The port folder is the Pack value **Port folder** (default `_port/`). The original code at the recorded commit is the source of truth (BR-1): when the inventory leaves something unclear, read the original through the Pack value **Reference source**; never change, build or run it.

## 1. Start

1. Write down the start time (date and time): the roadmap's cost row needs it (BR-9).
2. This skill needs a green inventory: `_port/inventory.md` must exist and `node scripts/port.mjs check` must print `port check: green`. When the inventory is missing or the check is not green, stop: say which line is red, and that `analyse-source` comes first.
3. Branch (BR-11): the roadmap shares the analysis's branch, named by the Pack value **Port branch**. When there is no commit to branch from, stop and say so.
4. Read the stack guidance: the guideline of role `porting`, the rule under `.claude/rules/` whose first line after the frontmatter is `<!-- guideline: porting -->`, when one is installed. Find it by that line, not by its name. Its Replace candidates and its parity harness inform the classes and the first item; each stays a proposal (BR-3).

## 2. Group and order

1. Group the inventory into items a user or the system can observe afterwards: one item per feature or per coherent part of one, with the entry points, data and cross-cutting parts it needs. Every `F-`, `X-`, `D-` and `EP-` id of the inventory is covered by at least one item; an id covered by two items is allowed.
2. The first item is the parity harness (BR-10): `P-000`, covering `harness`: the target's skeleton and the first parity test green on both, on the original as the reference run starts it (its Reset and Start commands, `_port/reference-run.md`). The harness does not start the original itself: making the original run is the reference run's. It establishes the Verification Commands and the reference gate, the gate's commands built on the reference run's.
3. Order the items by dependency: every item it depends on stands earlier in the table, and the table's order is the execution order. Ids are `P-` with three digits and never change once written; a new item gets the next free id.

## 3. Classify

Each item gets one class (BR-2), with a justification of one line or more in Why:

- **Port**: the same behaviour in the same structure, translated.
- **Redesign**: the same observable behaviour in another structure, because the target platform has no equivalent or a clearly better native way.
- **Replace**: a maintained library or a platform feature does it.
- **Drop**: not carried over.

When the value is equal, choose Replace over Redesign, and Redesign over Port. Mark an item ⚠️ under Risk when it touches a risk area of the Project settings (BR-12). Every new item starts `todo`, its cost cells empty.

## 4. Propose the deviations

A deviation (BR-3) is every Drop, Replace and Redesign, and every deliberate change of observable behaviour inside an item (kind Change). Write each as one row of `_port/deviations.md`: `DEV-<n>`, its item, its kind, what the original does with its source path, what the port does instead, why, and your recommendation. Each row is a proposal with a recommendation, with decision `open` and no date. This skill never writes a decision: only the owner writes approved or rejected and the date. Put the item's deviation ids in its Deviations cell. A rejected deviation stays as history; its item is reclassified here with a new justification.

## 5. Questions

What the inventory and the original cannot settle goes into the roadmap's Questions for the owner as `Q-<n>`, with the recommended answer first (BR-8). Attended, you may also ask the owner. With `ZYGGY_JOB` set, put no question in the conversation: write it into the roadmap, go on with everything that does not depend on its answer, and the final answer names the ids that wait.

## 6. End

End on `node scripts/port.mjs check` green: repair every line it names in the roadmap or the deviation list, never in the original, and run it again until it prints `port check: green`. No placeholder of the templates may remain.

Then write down the end time and fill the Costs: the Costs row `reference run` from the Cost section of `_port/reference-run.md` when it is still empty, the row `analyse` from `analyse-source`'s final answer when it is still empty, and the Costs row `roadmap`: Start, End, Elapsed (from the two), agent cost `pending` (never estimated: the job runner or the owner writes the figure) and owner time `pending` (the owner's to write) (BR-9). Add a line to Status with the date and what waits.

The final answer:

- the check's last line, quoted;
- the items in order, with class and dependencies, and the ⚠️ items;
- the deviation ids, each with its recommendation: the owner decides each, and nothing else;
- what waits for the owner: the deviation ids and the question ids, each question with its recommended answer;
- the cost row of the roadmap;
- the next step: after the owner's decisions and the commit of the roadmap, `node scripts/port.mjs next` names the first item that is free.

Commit only when the owner asks (BR-11).
