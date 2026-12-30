# Roadmap: <application name>

- **Reference**: `<the original's folder> @ <the full commit>`

## Items

The table's order is the execution order. The first item is the parity harness (it covers `harness`; no other item does). Every `F-`, `X-`, `D-` and `EP-` id of the inventory is covered by at least one item, and every id an item covers is the inventory's. A Drop of a whole project that no other row of the inventory refers to covers that project's `PRJ-` id. A row refers to a project when one of its source paths lies in the project's folder; a row whose path holds the project's folder from above does not refer to it, and a file that lists projects (a solution file, whose folder holds other projects) is a file, not its folder.

Size, the scale of the inventory: **S** fits in one session, **M** takes two or three, **L** more than three (split it when it can be split); `-` for a Drop, which ports nothing. An item takes, as a starting point, the largest Size of the rows it covers that have one (projects and features), one step up when it covers two or more rows of that size (two S make an M, two M an L); an item that covers no project or feature is sized by the same scale from the lines of the original its rows name. Raise the starting point, never lower it, when the rows without a Size it covers (entry points, data model, cross-cutting) carry more work than it shows, and give the reason in Why. Risk is ⚠️ when the item touches a risk area of the Project settings, and always when a row of the inventory it covers is ⚠️: a Drop too, so the roadmap shows what is dropped from a risk area; a dropped item needs no Security review line, since it has no target paths (BR-22). Deviations lists every deviation that names the item; a port-wide one (Item `all`) need not be listed. Code is written in backticks. A question of another artefact is named with that artefact before its id, `inventory Q-12` or `reference run Q-5`, never put in backticks; a bare `Q-3` is one of the Questions for the owner below.

| # | Item | Covers | Depends on | Class | Size | Why | Deviations | Risk | State | Agent cost | Elapsed | Owner time |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| P-000 | <the target's skeleton, and one parity test green on both, on the original as the reference run starts it> | harness | | <Port, Redesign, Replace or Drop> | <S, M, L, or - for a Drop> | <the justification> | | | todo | | | |

## Costs

The row `analyse` is read from the Cost section of the inventory, where the analysis keeps it. Start and End are a date and a time, never `pending`; Elapsed and Owner time hours and minutes; Agent cost a figure with its unit; these three `pending` until they are written. Each is `not recorded` for a figure nobody recorded and nobody can any more, and empty until the phase is reached. The items' cost cells take the same grammar.

| Phase | Start | End | Agent cost | Elapsed | Owner time |
|---|---|---|---|---|---|
| reference run | | | | | |
| analyse | <YYYY-MM-DD HH:MM> | <YYYY-MM-DD HH:MM> | pending | <0h 00m> | pending |
| roadmap | | | | | |
| close | | | | | |

## Questions for the owner

A question is decided when it has an answer. The recommended answer comes first.

| Id | Question | Recommended answer | Answer | Date |
|---|---|---|---|---|
| Q-1 | <the question> | <the recommended answer> | | |

## Edge behaviour

The original's edge behaviour per item, read by the pre-flight of a batch (`plan-roadmap` § Pre-flight of a batch) before the item is built: Kind is one of crash (what the original does when one of its entry points fails), leftover state (what an aborted or failed action leaves behind), restart (what survives a restart, and what is lost), validation gap (the input it accepts unchecked). One row per case; an item of the batch has at least one row for each kind, `nothing of this kind` in The original does when it has none. The Ruling is `follows the original` when the port does the same, or the owner's ruling; while the owner has not ruled it holds the recommended ruling as `recommended: <ruling>`, and `node scripts/port.mjs next` holds the item until the Ruling holds a ruling. A ruling that makes the port behave otherwise is a deviation (kind Change) in `_port/deviations.md`, named in the Ruling.

| Item | Kind | The original does | Ruling |
|---|---|---|---|

## Class rulings

The owner's rulings for a whole class of cases in this port (BR-33), one row each, so that a case a ruling covers is never asked again per item. The rulings of the porting rule's BR-33 hold for every port and need no row here.

| Class | Ruling | Date |
|---|---|---|

## Package upgrades

The costly upgrades (BR-30), one row per package, written by `node scripts/port.mjs upgrade` when a package's upgrade to its latest stable version for the target turns the build, the feature gate or the port check red: it is undone, and waits here for the owner. Tried holds the date and the commit of the trial; Estimated rework its build errors, the files they are in and its failing tests. The Ruling is the owner's: `upgrade now` (an item is added to the roadmap with the estimated rework), the package held back by an approved deviation in BR-30's form (`Microsoft.EntityFrameworkCore 9.0.11 held back by DEV-31`), or `later 2027-03-01` with a date. An empty Ruling is a question for the owner: `node scripts/port.mjs check` warns, never fails, and `check --close` is red until it is ruled. A cheap upgrade is simply done and writes no row.

| Package | From | To | Tried | Estimated rework | Ruling |
|---|---|---|---|---|---|

## Status

At the close, when an item is ⚠️, the one security review of the ⚠️ items writes its outcome here as one line (BR-22): `- **Security review**: YYYY-MM-DD, the outcome or the report's path`.

- <YYYY-MM-DD>: <what happened>
