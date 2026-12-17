---
name: plan-roadmap
description: "Phase 3 of a port: turn the checked inventory into one roadmap for the whole application (items in execution order by dependency, the parity harness first, each classified Port, Redesign, Replace or Drop) and propose every deviation for the owner to decide, checked by port.mjs. Use when the inventory is green and there is no roadmap yet, or when the owner rejected a deviation and its item must be reclassified, or with `preflight` before a batch of items is built, to list every deviation, open question and scope doubt of the next items with a recommendation for the owner to answer in one sitting."
argument-hint: "Nothing, the items to plan again, or preflight [<n>]"
---

# Plan the roadmap

Phase 3 of the porting process (`.claude/rules/porting.md`). This skill writes only `_port/roadmap.md` and `_port/deviations.md`, made from `.claude/templates/port-roadmap-template.md` and `.claude/templates/port-deviations-template.md`. The port folder is the Pack value **Port folder** (default `_port/`). The original code at the recorded commit is the source of truth (BR-1): when the inventory leaves something unclear, read the original through the Pack value **Reference source**; never change, build or run it.

## 1. Start

1. Write down the start time (date and time): the roadmap's cost row needs it (BR-9).
2. This skill needs a green inventory: `_port/inventory.md` must exist and `node scripts/port.mjs check` must print `port check: green`. When the inventory is missing or the check is not green, stop: say which line is red, and that `analyse-source` comes first.
3. Branch (BR-11): the roadmap shares the branch of the reference run and the analysis, `port/reference-run` (its base named in the Pack value **Port branch**). When there is no commit to branch from, stop and say so.
4. Read the stack guidance: the guideline of role `porting`, the rule under `.claude/rules/` whose first line after the frontmatter is `<!-- guideline: porting -->`, when one is installed. Find it by that line, not by its name. Its Replace candidates and its parity harness inform the classes and the first item; each stays a proposal (BR-3).

## 2. Group and order

1. Group the inventory into items a user or the system can observe afterwards: one item per feature or per coherent part of one, with the entry points, data and cross-cutting parts it needs. Every `F-`, `X-`, `D-` and `EP-` id of the inventory is covered by at least one item; an id covered by two items is allowed. Covers holds `harness` (the first item only) or ids of the inventory, nothing else: `port.mjs check` is red on an id the inventory does not have. A Drop of a whole project that no other row of the inventory refers to covers that project's `PRJ-` id. A row refers to a project when one of its source paths lies in the project's folder; a row whose path holds the project's folder from above does not refer to it (the solution's folder does not refer to the projects in it), and a file that lists projects (a solution file, whose folder holds other projects) is a file, not its folder. When `check` names the rows that refer to the dropped project, the Drop covers those rows instead of its `PRJ-` id.
2. The first item is the parity harness (BR-10): `P-000`, covering `harness`: the target's skeleton and the first parity test green on both, on the original as the reference run starts it (its Reset and Start commands, `_port/reference-run.md`). The harness does not start the original itself: making the original run is the reference run's. It establishes the Verification Commands and the reference gate, the gate's commands built on the reference run's. When the skill `scaffold-solution` is installed (it comes with the stack pack that writes a target's solution), the target's skeleton is the one that skill writes, run inside `P-000` on that item's branch, with the solution's name and subsystems this roadmap gives; the sample slice only when no item of the roadmap yet crosses every layer.
3. Order the items by dependency: every item it depends on stands earlier in the table, and the table's order is the execution order. Ids are `P-` with three digits and never change once written; a new item gets the next free id.

## 3. Classify

Each item gets one class (BR-2), with a justification of one line or more in Why:

- **Port**: the same behaviour in the same structure, translated.
- **Redesign**: the same observable behaviour in another structure, because the target platform has no equivalent or a clearly better native way.
- **Replace**: a maintained library or a platform feature does it.
- **Drop**: not carried over.

When the value is equal, choose Replace over Redesign, and Redesign over Port. Mark an item ⚠️ under Risk when it touches a risk area of the Project settings (BR-12), and always when a row of the inventory it covers is ⚠️: the inventory's Risk carries over, and `port.mjs check` is red on an item that drops it. This holds for a Drop too: it stays ⚠️, so the roadmap shows what is dropped from a risk area, and as a dropped item it needs no Security review line, having no target paths (BR-22). Each item gets a Size on the inventory's scale, one of S, M, L, or `-` for a Drop: S fits in one session, M takes two or three, L more than three, and is split when it can be split. Take the Size from the inventory, never by another measure such as the lines alone: an item takes, as a starting point, the largest Size of the rows it covers that have one (projects and features), one step up when it covers two or more rows of that size (two S make an M, two M an L); an item that covers no project or feature is sized by the same scale from the lines of the original its rows name. Raise the starting point, never lower it, when the rows without a Size the item covers (entry points, data model, cross-cutting) carry more work than it shows, such as an item that carries the whole schema, and give the reason in Why. Every new item starts `todo`, its cost cells empty.

## 4. Propose the deviations

A deviation (BR-3) is every Drop, Replace and Redesign, and every deliberate change of observable behaviour inside an item (kind Change). Write each as one row of `_port/deviations.md`: `DEV-<n>`, its item, its kind, what the original does with its source path, what the port does instead, why, and your recommendation. Each row is a proposal with a recommendation, with decision `open` and no date. This skill never writes a decision: only the owner writes approved or rejected and the date. Put the item's deviation ids in its Deviations cell. A rejected deviation stays as history; its item is reclassified here with a new justification.

Versions (BR-30): the runtime and the framework are the target's, as the Project settings name it, never moved to a newer one by a proposal; every library is at its latest stable version that supports the target, and a newer version that needs a newer framework is not outdated. A library of the original with no maintained version on the target gets a Replace deviation for its maintained successor, recommended Approve (the stack guideline names the usual successors). An older version of a maintained library is simply upgraded: no deviation, and never a deviation to keep an old version for parity's sake. A behaviour change a user can see that comes only from an upgrade is a deviation of kind Change, proposed with its recommendation. A library that must be held back (a breaking change the port cannot absorb yet, a licence, a known defect in its latest version) gets a deviation proposed with its reason, and once it is approved its line in the roadmap's Status reads `<package> <version> held back by DEV-<n>`, so that `node scripts/port.mjs check` accepts it.

A deviation that holds for several items names each in its Item cell, several separated by a comma, and each of them lists it in its Deviations cell. One that holds for the whole port (port-wide, such as: every state change is protected against request forgery) has `all` as its Item: it is decided once, no item needs to list it in its Deviations cell, and until it is approved every item waits for it (BR-3).

## 5. Questions

What the inventory and the original cannot settle goes into the roadmap's Questions for the owner as `Q-<n>`, with the recommended answer first (BR-8). Attended, you may also ask the owner. With `ZYGGY_JOB` set, put no question in the conversation: write it into the roadmap, go on with everything that does not depend on its answer, and the final answer names the ids that wait. An item whose row names an undecided question (in its Why, for instance) waits for it: `port.mjs next` holds it back until the question has an answer.

How the parity tests reach both applications: when the target's UI does not post forms (its pages are driven over a live connection, or run in the browser and call the port's API, instead), the choice is the owner's, so add it to Questions for the owner with the two means: plain HTTP for reads, redirects and JSON; a headless browser driving the same steps on both applications, with one selector map per application, and the state left behind read the same way on both. This skill does not decide it; the stack guidance says which targets need the question.

## 6. End

End on `node scripts/port.mjs check` green: repair every line it names in the roadmap or the deviation list, never in the original, and run it again until it prints `port check: green`. No placeholder of the templates may remain. Code (a type, a call, an attribute) is written in backticks: angle brackets in backticks are code, no placeholder. Every id the roadmap and the deviation list name exists where it is defined (an inventory id in the inventory, a need in the reference run, a question in the roadmap's own Questions for the owner); a text that only looks like an id is written in backticks. A question of another artefact is named with that artefact before its id, `inventory Q-12` or `reference run Q-5`, in the roadmap and in the deviation list alike: `port.mjs check` looks it up there, and `next` does not hold an item back for it. It is never hidden in backticks.

Then write down the end time and fill the Costs: the Costs row `reference run` from the Cost section of `_port/reference-run.md` when it is still empty, the row `analyse` from the Cost section of `_port/inventory.md`, where the analysis keeps it (`port.mjs cost` reads it from there too), and the Costs row `roadmap`: Start, End, Elapsed (from the two), agent cost `pending` (never estimated: the job runner or the owner writes the figure) and owner time `pending` (the owner's to write) (BR-9). Add a line to Status with the date and what waits.

The final answer:

- the check's last line, quoted;
- the items in order, with class and dependencies, and the ⚠️ items;
- the deviation ids, each with its recommendation: the owner decides each, and nothing else;
- what waits for the owner: the deviation ids and the question ids, each question with its recommended answer;
- the cost row of the roadmap;
- the next step: once the owner decided and the roadmap is committed, `node scripts/port.mjs next` names the first item that is free.

This skill never commits on its own: it commits when the owner asks, in the session or in the text of the job the owner sent (BR-11).

## Pre-flight of a batch

Given `preflight` (and a count, 3 when none is given), this skill does only this, before the items are built (BR-32): it asks the owner every decision the next items need in one sitting, so that no item stops half-way for one.

1. Run `node scripts/port.mjs preflight [<n>]`: it names the next `<n>` `todo` rows in roadmap order and lists each open deviation that concerns them with its recommendation, each undecided question of the roadmap with its recommended answer, each dependency not yet ended and each item of size L.
2. Read each named row's source paths in the original (BR-1) and the port's code it will touch, and look for what the row does not settle: a deviation nobody proposed yet (a behaviour the target cannot keep as it is, a library to replace), a question (a behaviour the code leaves unclear), and a scope doubt (a part of the original the row neither clearly covers nor leaves out, an item of size L to split). Read the roadmap's `## Class rulings` and the rule's BR-33 first: a case a ruling covers is not asked again.
3. Propose each as § 4 and § 5 say, with a recommendation first: a deviation with Decision `open` in `_port/deviations.md`, a question in the roadmap's Questions for the owner; a split as a question whose recommended answer names the new rows.
4. Run `node scripts/port.mjs check`: green. The final answer is one list for the owner: per item, every deviation, question and scope doubt by id, each with its recommendation, so the owner answers them in one sitting. Attended, ask them together, once; in a job, write them down and end with the ids that wait (BR-8).
